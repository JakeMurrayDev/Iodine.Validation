using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Iodine.Validation.Generator;

internal static class RulesParser
{
    public static ValidatorModel Parse(GeneratorAttributeSyntaxContext context, CancellationToken cancellationToken)
    {
        var symbol = (INamedTypeSymbol)context.TargetSymbol;
        var declaration = (ClassDeclarationSyntax)context.TargetNode;
        Compilation compilation = context.SemanticModel.Compilation;
        string? ns = symbol.ContainingNamespace.IsGlobalNamespace ? null : symbol.ContainingNamespace.ToDisplayString();
        var diagnostics = ImmutableArray.CreateBuilder<DiagnosticModel>();

        ImmutableArray<TypeDeclarationModel>.Builder chain = ImmutableArray.CreateBuilder<TypeDeclarationModel>();
        bool isGeneric = false;
        for (INamedTypeSymbol? t = symbol; t is not null; t = t.ContainingType)
        {
            chain.Insert(0, CreateTypeDeclaration(t));
            isGeneric |= !t.TypeParameters.IsEmpty;
        }

        ValidatorSettings settings = ValidatorSettings.Read(context.Attributes, compilation, cancellationToken);
        var model = new ValidatorModel(
            ns,
            new EquatableArray<TypeDeclarationModel>(chain.ToImmutable()),
            symbol.ToDisplayString(Symbols.FullyQualified),
            ModelType: null,
            ModelIsReferenceType: false,
            IsGeneric: isGeneric,
            HasInstance: Symbols.HasInstance(symbol),
            StopOnFirstFailure: settings.StopOnFirstFailure,
            Lifetime: settings.Lifetime,
            SetNames: default,
            Usings: default,
            StaticArgs: default,
            Nodes: default,
            Diagnostics: default,
            ParallelExecution: settings.ParallelExecution);

        bool emittable = CheckPartial(symbol, diagnostics);
        if (!symbol.IsSealed)
        {
            diagnostics.Add(DiagnosticFactory.Create(DiagnosticDescriptors.ValidatorMustBeSealed, declaration.Identifier.GetLocation(), symbol.Name));
        }

        ITypeSymbol? modelType = Symbols.ValidatedType(symbol);
        if (modelType is null)
        {
            diagnostics.Add(DiagnosticFactory.Create(DiagnosticDescriptors.ValidatorMustDeriveFromValidator, declaration.Identifier.GetLocation(), symbol.Name));
            emittable = false;
        }

        if (!emittable || modelType is null)
        {
            return model with { Diagnostics = new EquatableArray<DiagnosticModel>(diagnostics.ToImmutable()) };
        }

        ReportMutableModel(modelType, declaration, diagnostics);

        model = model with
        {
            ModelType = modelType.ToDisplayString(Symbols.FullyQualified),
            ModelIsReferenceType = modelType.IsReferenceType,
        };

        MethodDeclarationSyntax? rules = FindRules(symbol, modelType, declaration, diagnostics);
        if (rules is null)
        {
            return model with { Diagnostics = new EquatableArray<DiagnosticModel>(diagnostics.ToImmutable()) };
        }

        SemanticModel semanticModel = rules.SyntaxTree == context.SemanticModel.SyntaxTree
            ? context.SemanticModel
            : compilation.GetSemanticModel(rules.SyntaxTree);

        var parser = new ParserContext(compilation, semanticModel, symbol, modelType, settings, diagnostics, cancellationToken);
        string parameter = rules.ParameterList.Parameters[0].Identifier.ValueText;
        var scope = new Scope(parameter, ImmutableHashSet.Create(parameter));
        parser.InParallel = settings.ParallelExecution;
        ImmutableArray<RuleNodeModel> nodes = BodyParser.ParseBody(parser, rules.Body, rules.ExpressionBody?.Expression, scope);
        if (settings.ParallelExecution && !AsyncShape.MayBeAsync(nodes))
        {
            diagnostics.Add(DiagnosticFactory.Create(DiagnosticDescriptors.ParallelWithoutAsyncRules, declaration.Identifier.GetLocation(), symbol.Name));
        }

        return model with
        {
            SetNames = new EquatableArray<string>(parser.SetNames),
            Usings = new EquatableArray<string>(Usings(rules, semanticModel, cancellationToken)),
            StaticArgs = new EquatableArray<StaticArgModel>(parser.StaticArgs),
            Nodes = new EquatableArray<RuleNodeModel>(nodes),
            Diagnostics = new EquatableArray<DiagnosticModel>(diagnostics.ToImmutable()),
        };
    }

    private static bool CheckPartial(INamedTypeSymbol symbol, ImmutableArray<DiagnosticModel>.Builder diagnostics)
    {
        bool partial = true;
        for (INamedTypeSymbol? t = symbol; t is not null; t = t.ContainingType)
        {
            foreach (SyntaxReference reference in t.DeclaringSyntaxReferences)
            {
                if (reference.GetSyntax() is TypeDeclarationSyntax type && !type.Modifiers.Any(SyntaxKind.PartialKeyword))
                {
                    diagnostics.Add(DiagnosticFactory.Create(DiagnosticDescriptors.ValidatorMustBePartial, type.Identifier.GetLocation(), t.Name));
                    partial = false;
                }
            }
        }

        return partial;
    }

    private static MethodDeclarationSyntax? FindRules(
        INamedTypeSymbol symbol,
        ITypeSymbol modelType,
        ClassDeclarationSyntax declaration,
        ImmutableArray<DiagnosticModel>.Builder diagnostics)
    {
        MethodDeclarationSyntax? found = null;
        bool any = false;
        string modelName = modelType.ToDisplayString();

        foreach (IMethodSymbol method in symbol.GetMembers("Rules").OfType<IMethodSymbol>())
        {
            MethodDeclarationSyntax? syntax = method.DeclaringSyntaxReferences
                .Select(static r => r.GetSyntax())
                .OfType<MethodDeclarationSyntax>()
                .FirstOrDefault(static m => m.Body is not null || m.ExpressionBody is not null);
            if (syntax is null)
            {
                continue;
            }

            any = true;
            bool valid = method.IsStatic
                && method.ReturnsVoid
                && method.TypeParameters.IsEmpty
                && Symbols.Only(method.Parameters) is { RefKind: RefKind.None } parameter
                && Symbols.Is(parameter.Type, Symbols.RuleSet)
                && SymbolEqualityComparer.Default.Equals(((INamedTypeSymbol)parameter.Type).TypeArguments[0], modelType);

            if (!valid)
            {
                diagnostics.Add(DiagnosticFactory.Create(DiagnosticDescriptors.InvalidRulesSignature, syntax.Identifier.GetLocation(), symbol.Name, modelName));
            }
            else if (found is not null)
            {
                diagnostics.Add(DiagnosticFactory.Create(DiagnosticDescriptors.DuplicateRulesMethod, syntax.Identifier.GetLocation(), symbol.Name));
            }
            else
            {
                found = syntax;
            }
        }

        if (!any)
        {
            diagnostics.Add(DiagnosticFactory.Create(DiagnosticDescriptors.MissingRulesMethod, declaration.Identifier.GetLocation(), symbol.Name, modelName));
        }

        return found;
    }

    private static void ReportMutableModel(ITypeSymbol modelType, ClassDeclarationSyntax declaration, ImmutableArray<DiagnosticModel>.Builder diagnostics)
    {
        if (modelType is ITypeParameterSymbol || ProtoSymbols.IsMessage(modelType))
        {
            return;
        }

        foreach (ITypeSymbol type in Symbols.SelfAndBases(modelType))
        {
            foreach (ISymbol member in type.GetMembers())
            {
                bool mutable = member switch
                {
                    IPropertySymbol { IsStatic: false, DeclaredAccessibility: Accessibility.Public, SetMethod: { DeclaredAccessibility: Accessibility.Public, IsInitOnly: false } } => true,
                    IFieldSymbol { IsStatic: false, IsConst: false, IsReadOnly: false, IsImplicitlyDeclared: false, DeclaredAccessibility: Accessibility.Public } => true,
                    _ => false,
                };

                if (mutable)
                {
                    diagnostics.Add(DiagnosticFactory.Create(DiagnosticDescriptors.ValidatedTypeIsMutable, declaration.Identifier.GetLocation(), modelType.Name, member.Name));
                    return;
                }
            }
        }
    }

    private static ImmutableArray<string> Usings(MethodDeclarationSyntax rules, SemanticModel semanticModel, CancellationToken cancellationToken)
    {
        var directives = new List<UsingDirectiveSyntax>();
        foreach (SyntaxNode ancestor in rules.Ancestors().Reverse())
        {
            switch (ancestor)
            {
                case CompilationUnitSyntax unit:
                    directives.AddRange(unit.Usings);
                    break;
                case BaseNamespaceDeclarationSyntax ns:
                    directives.AddRange(ns.Usings);
                    break;
            }
        }

        var lines = ImmutableArray.CreateBuilder<string>();
        foreach (UsingDirectiveSyntax directive in directives)
        {
            if (directive.GlobalKeyword.RawKind != 0 || Using(directive, semanticModel, cancellationToken) is not { } line || lines.Contains(line))
            {
                continue;
            }

            lines.Add(line);
        }

        return lines.ToImmutable();
    }

    private static string? Using(UsingDirectiveSyntax directive, SemanticModel semanticModel, CancellationToken cancellationToken)
    {
        TypeSyntax target = directive.NamespaceOrType;
        ISymbol? symbol = semanticModel.GetSymbolInfo(target, cancellationToken).Symbol;
        string? name = symbol switch
        {
            INamespaceSymbol { IsGlobalNamespace: false } ns => ns.ToDisplayString(Symbols.FullyQualified),
            ITypeSymbol type and not IErrorTypeSymbol => type.ToDisplayString(Symbols.FullyQualified),
            _ => directive.Alias is not null ? target.ToString() : null,
        };

        if (name is null)
        {
            return null;
        }

        string unsafeKeyword = directive.UnsafeKeyword.RawKind != 0 ? "unsafe " : "";
        if (directive.Alias is { } alias)
        {
            return "using " + unsafeKeyword + alias.Name.Identifier.ValueText + " = " + name + ";";
        }

        return directive.StaticKeyword.RawKind != 0 ? "using static " + unsafeKeyword + name + ";" : "using " + name + ";";
    }

    private static TypeDeclarationModel CreateTypeDeclaration(INamedTypeSymbol symbol)
    {
        string keyword = symbol switch
        {
            { IsRecord: true, TypeKind: TypeKind.Struct } => "record struct",
            { IsRecord: true } => "record",
            { TypeKind: TypeKind.Struct } => "struct",
            { TypeKind: TypeKind.Interface } => "interface",
            _ => "class",
        };

        string name = symbol.TypeParameters.IsEmpty
            ? symbol.Name
            : symbol.Name + "<" + string.Join(", ", symbol.TypeParameters.Select(static p => p.Name)) + ">";

        return new TypeDeclarationModel(keyword, name, symbol.MetadataName);
    }
}
