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

internal sealed class AsyncCheck
{
    public AsyncCheck(string failureCondition, IMethodSymbol? method, bool usesInstance)
    {
        FailureCondition = failureCondition;
        Method = method;
        UsesInstance = usesInstance;
    }

    public string FailureCondition { get; }

    public IMethodSymbol? Method { get; }

    public bool UsesInstance { get; }
}

internal static class Predicates
{
    private const string AsyncArity = "2 or 3";

    public static AsyncCheck? LowerAsync(ParserContext context, FluentCall call, Scope scope)
    {
        if (Symbols.Only(call.Arguments) is not { NameColon: null, RefKindKeyword.RawKind: 0 } argument)
        {
            context.Report(DiagnosticDescriptors.InvalidPredicate, call.NameSyntax, call.Name, AsyncArity);
            return null;
        }

        return argument.Expression switch
        {
            LambdaExpressionSyntax lambda => LowerAsyncLambda(context, call, lambda, scope),
            IdentifierNameSyntax or GenericNameSyntax or MemberAccessExpressionSyntax => LowerAsyncMethodGroup(context, call, argument.Expression),
            _ => InvalidAsync(context, call, argument.Expression),
        };
    }

    private static AsyncCheck? LowerAsyncLambda(ParserContext context, FluentCall call, LambdaExpressionSyntax lambda, Scope scope)
    {
        if (lambda.ExpressionBody is not { } body)
        {
            context.Report(DiagnosticDescriptors.LambdaMustHaveExpressionBody, lambda, call.Name);
            return null;
        }

        ImmutableArray<string> replacements = Lambdas.Parameters(lambda).Length switch
        {
            2 => [Selectors.Value, Selectors.CancellationToken],
            3 => [Selectors.Instance, Selectors.Value, Selectors.CancellationToken],
            _ => default,
        };

        if (replacements.IsDefault)
        {
            return InvalidAsync(context, call, lambda);
        }

        bool isAsyncLambda = lambda.AsyncKeyword.RawKind != 0;
        ITypeSymbol? type = context.SemanticModel.GetTypeInfo(body, context.CancellationToken).Type;
        if (!isAsyncLambda && type?.SpecialType == SpecialType.System_Boolean)
        {
            context.Report(DiagnosticDescriptors.MustAsyncCheckIsSync, lambda, DiagnosticFactory.Shorten(lambda));
            return null;
        }

        string? inlined = Lambdas.Inline(context, lambda, body, replacements, scope);
        if (inlined is null)
        {
            return null;
        }

        string failure = isAsyncLambda ? "!" + inlined : "!await " + inlined + ".ConfigureAwait(false)";
        return new AsyncCheck(failure, null, UsesInstance(context, body));
    }

    private static AsyncCheck? LowerAsyncMethodGroup(ParserContext context, FluentCall call, ExpressionSyntax expression)
    {
        ImmutableArray<IMethodSymbol> candidates = Candidates(context, expression);
        IMethodSymbol? method = candidates
            .Where(static m => Symbols.IsAsyncCheck(m.ReturnType) && Symbols.TakesCancellationToken(m) && m.Parameters.Length is 2 or 3)
            .OrderBy(static m => m.Parameters.Length)
            .FirstOrDefault();

        if (method is null)
        {
            if (candidates.FirstOrDefault(static m => Symbols.IsAsyncCheck(m.ReturnType)) is { } withoutToken)
            {
                context.Report(RuleStubDiagnostics.AsyncCheckNeedsCancellationToken, expression, withoutToken.Name);
                return null;
            }

            if (candidates.Any(static m => m.ReturnType.SpecialType == SpecialType.System_Boolean))
            {
                context.Report(DiagnosticDescriptors.MustAsyncCheckIsSync, expression, DiagnosticFactory.Shorten(expression));
                return null;
            }

            return InvalidAsync(context, call, expression);
        }

        string? target = Target(context, method, expression);
        if (target is null)
        {
            return InvalidAsync(context, call, expression);
        }

        string arguments = method.Parameters.Length == 3
            ? Selectors.Instance + ", " + Selectors.Value + ", " + Selectors.CancellationToken
            : Selectors.Value + ", " + Selectors.CancellationToken;

        return new AsyncCheck("!await " + target + "(" + arguments + ").ConfigureAwait(false)", method, !method.IsStatic);
    }

    private static AsyncCheck? InvalidAsync(ParserContext context, FluentCall call, SyntaxNode node)
    {
        context.Report(DiagnosticDescriptors.InvalidPredicate, node, call.Name, AsyncArity);
        return null;
    }

    public static bool UsesInstance(ParserContext context, ExpressionSyntax body)
    {
        foreach (SimpleNameSyntax name in body.DescendantNodesAndSelf().OfType<SimpleNameSyntax>())
        {
            ISymbol? symbol = context.SemanticModel.GetSymbolInfo(name, context.CancellationToken).Symbol;
            if (Symbols.IsPrimaryParameter(symbol, context.Validator)
                || (symbol is { IsStatic: false } and (IFieldSymbol or IPropertySymbol or IMethodSymbol)
                    && SymbolEqualityComparer.Default.Equals(symbol.ContainingType?.OriginalDefinition, context.Validator.OriginalDefinition)))
            {
                return true;
            }
        }

        return body.DescendantNodesAndSelf().Any(static n => n is ThisExpressionSyntax);
    }

    private static ImmutableArray<IMethodSymbol> Candidates(ParserContext context, ExpressionSyntax expression)
    {
        SymbolInfo info = context.SemanticModel.GetSymbolInfo(expression, context.CancellationToken);
        ImmutableArray<IMethodSymbol> methods = [.. (info.Symbol is { } symbol ? [symbol] : info.CandidateSymbols).OfType<IMethodSymbol>()];
        return methods.IsEmpty
            ? [.. context.SemanticModel.GetMemberGroup(expression, context.CancellationToken).OfType<IMethodSymbol>()]
            : methods;
    }

    private static string? Target(ParserContext context, IMethodSymbol method, ExpressionSyntax expression)
    {
        string target;
        if (SymbolEqualityComparer.Default.Equals(method.ContainingType.OriginalDefinition, context.Validator.OriginalDefinition))
        {
            if (!method.IsStatic && expression is MemberAccessExpressionSyntax { Expression: not ThisExpressionSyntax })
            {
                return null;
            }

            string name = expression is MemberAccessExpressionSyntax member ? member.Name.Identifier.Text : ((SimpleNameSyntax)expression).Identifier.Text;
            target = method.IsStatic ? name : "this." + name;
        }
        else if (method.IsStatic)
        {
            target = method.ContainingType.ToDisplayString(Symbols.FullyQualified) + "." + method.Name;
        }
        else
        {
            return null;
        }

        if (expression is GenericNameSyntax generic)
        {
            target += generic.TypeArgumentList.ToString();
        }
        else if (expression is MemberAccessExpressionSyntax { Name: GenericNameSyntax genericMember })
        {
            target += genericMember.TypeArgumentList.ToString();
        }

        return target;
    }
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

        if (call.Name == "Must" && Symbols.IsAsyncCheck(context.SemanticModel.GetTypeInfo(body, context.CancellationToken).Type))
        {
            context.Report(DiagnosticDescriptors.MustCheckIsAsync, lambda, DiagnosticFactory.Shorten(lambda));
            return null;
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
            if (call.Name == "Must" && Candidates(context, expression).Any(static m => Symbols.IsAsyncCheck(m.ReturnType)))
            {
                context.Report(DiagnosticDescriptors.MustCheckIsAsync, expression, DiagnosticFactory.Shorten(expression));
                return null;
            }

            return Invalid(context, call, expression, kind);
        }

        string? target = Target(context, method, expression);
        if (target is null)
        {
            return Invalid(context, call, expression, kind);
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
