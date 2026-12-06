using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Iodine.Validation.Generator;

internal static class Children
{
    public static ChildModel? Resolve(ParserContext context, FluentCall call, ITypeSymbol? valueType)
    {
        bool include = valueType is null;
        if (Symbols.Only(call.TypeArguments) is not { } typeArgument || call.Arguments.Count != 0)
        {
            context.Report(DiagnosticDescriptors.NotAValidator, call.Invocation, DiagnosticFactory.Shorten(call.Invocation));
            return null;
        }

        if (context.SemanticModel.GetTypeInfo(typeArgument, context.CancellationToken).Type is not INamedTypeSymbol validator
            || validator.TypeKind == TypeKind.Error
            || !Symbols.IsValidator(validator, context.Compilation)
            || Symbols.ValidatedType(validator) is not { } validated)
        {
            context.Report(DiagnosticDescriptors.NotAValidator, typeArgument, typeArgument.ToString());
            return null;
        }

        ITypeSymbol source = valueType ?? context.ModelType;
        Conversion conversion = ((CSharpCompilation)context.Compilation).ClassifyConversion(source, validated);
        bool accepted = conversion.IsIdentity
            || (conversion.IsImplicit && conversion.IsReference)
            || (include && conversion.IsImplicit && conversion.IsBoxing);
        if (!accepted)
        {
            context.Report(
                DiagnosticDescriptors.ValidatorTypeMismatch,
                typeArgument,
                validator.ToDisplayString(),
                validated.ToDisplayString(),
                source.ToDisplayString());
            return null;
        }

        if (include && IncludeCycle(context, validator) is { } cycle)
        {
            context.Report(DiagnosticDescriptors.IncludeCycle, typeArgument, validator.ToDisplayString(), cycle);
            return null;
        }

        string? accessor = Accessor(context, validator);
        if (accessor is null)
        {
            context.Report(DiagnosticDescriptors.ValidatorNotResolvable, typeArgument, validator.ToDisplayString(), context.Validator.ToDisplayString());
            return null;
        }

        string validatorType = validator.ToDisplayString(Symbols.FullyQualified);
        return new ChildModel(
            validatorType,
            accessor,
            validatorType + ".Sets",
            new EquatableArray<string>(Symbols.IsInCompilation(validator, context.Compilation) ? SetNames(validator) : MetadataSetNames(validator)),
            !include && Symbols.CanBeNull(source),
            validator.OriginalDefinition.ToDisplayString(Symbols.FullyQualified),
            Symbols.IsMetadataAsyncValidator(validator, context.Compilation));
    }

    public static ImmutableArray<string> SetNames(INamedTypeSymbol validator)
    {
        var names = ImmutableArray.CreateBuilder<string>();
        if (Symbols.RulesSyntax(validator) is not { } rules)
        {
            return names.ToImmutable();
        }

        foreach (InvocationExpressionSyntax invocation in rules.DescendantNodes().OfType<InvocationExpressionSyntax>())
        {
            if (invocation.Expression is MemberAccessExpressionSyntax { Name.Identifier.ValueText: "RuleSet" }
                && invocation.ArgumentList.Arguments.Count == 2
                && SetName(invocation.ArgumentList.Arguments[0].Expression) is { } name
                && name != "Default"
                && !names.Contains(name))
            {
                names.Add(name);
            }
        }

        return names.ToImmutable();
    }

    private static ImmutableArray<string> MetadataSetNames(INamedTypeSymbol validator)
    {
        var names = ImmutableArray.CreateBuilder<string>();
        foreach (IFieldSymbol member in Symbols.GeneratedSets(validator)!.GetMembers().OfType<IFieldSymbol>())
        {
            if (member.HasConstantValue && member.Name != "Default")
            {
                names.Add(member.Name);
            }
        }

        return names.ToImmutable();
    }

    public static string? SetName(ExpressionSyntax expression) =>
        expression is MemberAccessExpressionSyntax { Name: IdentifierNameSyntax name, Expression: var sets }
        && (sets is IdentifierNameSyntax { Identifier.ValueText: "Sets" } || sets is MemberAccessExpressionSyntax { Name.Identifier.ValueText: "Sets" })
            ? name.Identifier.ValueText
            : null;

    private static string? Accessor(ParserContext context, INamedTypeSymbol validator)
    {
        if (Symbols.IsInCompilation(validator, context.Compilation) ? Symbols.HasInstance(validator) : Symbols.HasGeneratedInstance(validator))
        {
            return validator.ToDisplayString(Symbols.FullyQualified) + ".Instance";
        }

        foreach (ISymbol member in context.Validator.GetMembers())
        {
            if (member.IsImplicitlyDeclared)
            {
                continue;
            }

            ITypeSymbol? type = member switch
            {
                IFieldSymbol field => field.Type,
                IPropertySymbol { IsIndexer: false, GetMethod: not null } property => property.Type,
                _ => null,
            };

            if (type is not null && SymbolEqualityComparer.Default.Equals(type, validator))
            {
                return member.IsStatic
                    ? context.Validator.ToDisplayString(Symbols.FullyQualified) + "." + member.Name
                    : "this." + member.Name;
            }
        }

        foreach (IMethodSymbol constructor in context.Validator.InstanceConstructors)
        {
            bool primary = constructor.DeclaringSyntaxReferences.Any(static r => r.GetSyntax() is TypeDeclarationSyntax);
            if (!primary)
            {
                continue;
            }

            foreach (IParameterSymbol parameter in constructor.Parameters)
            {
                if (SymbolEqualityComparer.Default.Equals(parameter.Type, validator))
                {
                    return parameter.Name;
                }
            }
        }

        return null;
    }

    private static string? IncludeCycle(ParserContext context, INamedTypeSymbol target)
    {
        INamedTypeSymbol self = context.Validator.OriginalDefinition;
        var path = new List<INamedTypeSymbol> { self };
        var visited = new HashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default);
        return Visit(context, target.OriginalDefinition, self, path, visited)
            ? string.Join(" -> ", path.Select(static t => t.Name))
            : null;
    }

    private static bool Visit(ParserContext context, INamedTypeSymbol current, INamedTypeSymbol self, List<INamedTypeSymbol> path, HashSet<INamedTypeSymbol> visited)
    {
        path.Add(current);
        if (SymbolEqualityComparer.Default.Equals(current, self))
        {
            return true;
        }

        if (visited.Add(current))
        {
            foreach (INamedTypeSymbol next in Includes(context, current))
            {
                if (Visit(context, next, self, path, visited))
                {
                    return true;
                }
            }
        }

        path.RemoveAt(path.Count - 1);
        return false;
    }

    private static IEnumerable<INamedTypeSymbol> Includes(ParserContext context, INamedTypeSymbol validator)
    {
        if (!Symbols.IsInCompilation(validator, context.Compilation) || Symbols.RulesSyntax(validator) is not { } rules)
        {
            yield break;
        }

        SemanticModel model = rules.SyntaxTree == context.SemanticModel.SyntaxTree
            ? context.SemanticModel
            : context.Compilation.GetSemanticModel(rules.SyntaxTree);

        foreach (InvocationExpressionSyntax invocation in rules.DescendantNodes().OfType<InvocationExpressionSyntax>())
        {
            if (invocation.Expression is MemberAccessExpressionSyntax { Name: GenericNameSyntax { Identifier.ValueText: "Include" } include }
                && Symbols.Only(include.TypeArgumentList.Arguments) is { } argument
                && model.GetTypeInfo(argument, context.CancellationToken).Type is INamedTypeSymbol included
                && Symbols.IsSourceValidator(included, context.Compilation))
            {
                yield return included.OriginalDefinition;
            }
        }
    }
}
