using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Iodine.Validation.Generator;

internal static class OneOfParser
{
    private const string NoneCase = "None";

    public static ImmutableArray<RuleNodeModel> Parse(ParserContext context, List<FluentCall> calls, Scope scope)
    {
        var nodes = ImmutableArray.CreateBuilder<RuleNodeModel>();
        FluentCall root = calls[0];
        if (Symbols.Only(root.Arguments) is not { NameColon: null } argument)
        {
            context.Report(DiagnosticDescriptors.InvalidSelector, root.Invocation.ArgumentList, DiagnosticFactory.Shorten(root.Invocation.ArgumentList));
            return nodes.ToImmutable();
        }

        if (Selectors.Parse(context, argument.Expression) is not { Type.TypeKind: TypeKind.Enum } selector)
        {
            context.Report(DiagnosticDescriptors.InvalidSelector, argument, DiagnosticFactory.Shorten(argument));
            return nodes.ToImmutable();
        }

        ITypeSymbol enumType = selector.Type;
        string enumName = enumType.ToDisplayString(Symbols.FullyQualified);
        List<string> guards = [.. selector.NullGuards.Select(static g => g + " is not null")];
        var handled = new List<string>();
        var handledValues = new HashSet<ulong>();
        bool otherwise = false;

        foreach (FluentCall call in calls.Skip(1))
        {
            switch (call.Name)
            {
                case "When":
                    if (otherwise)
                    {
                        context.Report(DiagnosticDescriptors.OneOfOtherwiseNotLast, call.NameSyntax);
                    }

                    if (call.Arguments.Count != 2)
                    {
                        context.Report(DiagnosticDescriptors.OneOfCaseMustBeConstant, call.Invocation.ArgumentList, enumType.ToDisplayString());
                        break;
                    }

                    IFieldSymbol? field = Case(context, call.Arguments[0].Expression, enumType);
                    ImmutableArray<RuleNodeModel>? whenRules = BodyParser.Block(context, call, call.Arguments[1].Expression, scope);
                    if (field is null)
                    {
                        break;
                    }

                    if (!handledValues.Add(Literals.Bits(field.ConstantValue!)))
                    {
                        context.Report(DiagnosticDescriptors.DuplicateOneOfCase, call.Arguments[0], field.Name);
                        break;
                    }

                    string caseName = enumName + "." + field.Name;
                    handled.Add(caseName);
                    if (whenRules is { } children)
                    {
                        nodes.Add(Node([.. guards, selector.ValueExpression + " == " + caseName], children));
                    }

                    break;

                case "Otherwise":
                    if (otherwise)
                    {
                        context.Report(DiagnosticDescriptors.OneOfOtherwiseNotLast, call.NameSyntax);
                    }

                    otherwise = true;
                    if (call.Arguments.Count != 1)
                    {
                        context.Report(DiagnosticDescriptors.RuleBlockMustBeLambda, call.Invocation.ArgumentList, call.Name);
                        break;
                    }

                    if (BodyParser.Block(context, call, call.Arguments[0].Expression, scope) is { } rest)
                    {
                        List<string> conditions = [.. guards];
                        if (handled.Count != 0)
                        {
                            conditions.Add("!(" + selector.ValueExpression + " is " + string.Join(" or ", handled) + ")");
                        }

                        nodes.Add(Node(conditions, rest));
                    }

                    break;

                default:
                    context.Report(DiagnosticDescriptors.NotARuleSetCall, call.NameSyntax, call.Name, scope.ParameterName);
                    break;
            }
        }

        if (!otherwise && Unhandled(enumType, handledValues) is { Count: > 0 } missing)
        {
            context.Report(DiagnosticDescriptors.OneOfCasesNotHandled, root.NameSyntax, string.Join(", ", missing), enumType.ToDisplayString());
        }

        return nodes.ToImmutable();
    }

    private static RuleNodeModel Node(List<string> conditions, ImmutableArray<RuleNodeModel> children) =>
        new(
            RuleNodeKind.Condition,
            null,
            null,
            conditions.Count == 0 ? "true" : string.Join(" && ", conditions),
            null,
            null,
            new EquatableArray<RuleNodeModel>(children));

    private static IFieldSymbol? Case(ParserContext context, ExpressionSyntax expression, ITypeSymbol enumType)
    {
        if (context.SemanticModel.GetSymbolInfo(expression, context.CancellationToken).Symbol is IFieldSymbol { HasConstantValue: true } field
            && SymbolEqualityComparer.Default.Equals(field.ContainingType, enumType))
        {
            return field;
        }

        context.Report(DiagnosticDescriptors.OneOfCaseMustBeConstant, expression, enumType.ToDisplayString());
        return null;
    }

    private static List<string> Unhandled(ITypeSymbol enumType, HashSet<ulong> handled)
    {
        bool oneof = ProtoSymbols.IsOneofCase(enumType);
        var missing = new List<string>();
        var seen = new HashSet<ulong>(handled);
        foreach (IFieldSymbol member in enumType.GetMembers().OfType<IFieldSymbol>().Where(static f => f.HasConstantValue))
        {
            ulong bits = Literals.Bits(member.ConstantValue!);
            if ((oneof && member.Name == NoneCase && bits == 0) || !seen.Add(bits))
            {
                continue;
            }

            missing.Add(member.Name);
        }

        return missing;
    }
}
