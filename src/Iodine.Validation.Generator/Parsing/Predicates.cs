using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Iodine.Validation.Generator;

internal enum PredicateKind
{
    Instance,
    Value,
}

internal static class Predicates
{
    public static string? Lower(ParserContext context, FluentCall call, PredicateKind kind, Scope scope)
    {
        if (Symbols.Only(call.Arguments) is not { NameColon: null, RefKindKeyword.RawKind: 0 } argument)
        {
            context.Report(DiagnosticDescriptors.InvalidPredicate, call.NameSyntax, call.Name, Arity(kind));
            return null;
        }

        return argument.Expression switch
        {
            LambdaExpressionSyntax lambda => LowerLambda(context, call, lambda, kind, scope),
            IdentifierNameSyntax or GenericNameSyntax or MemberAccessExpressionSyntax => LowerMethodGroup(context, call, argument.Expression, kind),
            _ => Invalid(context, call, argument.Expression, kind),
        };
    }

    private static string? LowerLambda(ParserContext context, FluentCall call, LambdaExpressionSyntax lambda, PredicateKind kind, Scope scope)
    {
        if (lambda.ExpressionBody is not { } body)
        {
            context.Report(DiagnosticDescriptors.LambdaMustHaveExpressionBody, lambda, call.Name);
            return null;
        }

        ImmutableArray<string> replacements = (kind, Lambdas.Parameters(lambda).Length) switch
        {
            (PredicateKind.Instance, 1) => [Selectors.Instance],
            (PredicateKind.Value, 1) => [Selectors.Value],
            (PredicateKind.Value, 2) => [Selectors.Instance, Selectors.Value],
            _ => default,
        };

        if (replacements.IsDefault)
        {
            return Invalid(context, call, lambda, kind);
        }

        return Lambdas.Inline(context, lambda, body, replacements, scope);
    }

    public static string? LowerMethodGroup(ParserContext context, FluentCall call, ExpressionSyntax expression, PredicateKind kind)
    {
        SymbolInfo info = context.SemanticModel.GetSymbolInfo(expression, context.CancellationToken);
        IEnumerable<IMethodSymbol> methods = (info.Symbol is { } symbol ? [symbol] : info.CandidateSymbols)
            .OfType<IMethodSymbol>()
            .Where(static m => m.ReturnType.SpecialType == SpecialType.System_Boolean);

        if (!methods.Any())
        {
            methods = context.SemanticModel.GetMemberGroup(expression, context.CancellationToken)
                .OfType<IMethodSymbol>()
                .Where(static m => m.ReturnType.SpecialType == SpecialType.System_Boolean);
        }

        IMethodSymbol? method = methods
            .Where(m => kind == PredicateKind.Value ? m.Parameters.Length is 1 or 2 : m.Parameters.Length == 1)
            .OrderBy(static m => m.Parameters.Length)
            .FirstOrDefault();

        if (method is null)
        {
            return Invalid(context, call, expression, kind);
        }

        string target;
        if (SymbolEqualityComparer.Default.Equals(method.ContainingType.OriginalDefinition, context.Validator.OriginalDefinition))
        {
            target = method.Name;
        }
        else if (method.IsStatic)
        {
            target = method.ContainingType.ToDisplayString(Symbols.FullyQualified) + "." + method.Name;
        }
        else
        {
            return Invalid(context, call, expression, kind);
        }

        if (expression is GenericNameSyntax generic)
        {
            target += generic.TypeArgumentList.ToString();
        }
        else if (expression is MemberAccessExpressionSyntax { Name: GenericNameSyntax genericMember })
        {
            target += genericMember.TypeArgumentList.ToString();
        }

        string arguments = kind switch
        {
            PredicateKind.Instance => Selectors.Instance,
            _ when method.Parameters.Length == 2 => Selectors.Instance + ", " + Selectors.Value,
            _ => Selectors.Value,
        };

        return target + "(" + arguments + ")";
    }

    private static string? Invalid(ParserContext context, FluentCall call, SyntaxNode node, PredicateKind kind)
    {
        context.Report(DiagnosticDescriptors.InvalidPredicate, node, call.Name, Arity(kind));
        return null;
    }

    private static string Arity(PredicateKind kind) => kind == PredicateKind.Instance ? "1" : "1 or 2";
}
