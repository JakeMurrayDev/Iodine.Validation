using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Iodine.Validation.Generator;

internal sealed class RuleCallParts
{
    public List<string> CallArguments { get; } = [Selectors.Value];

    public List<RuleArgModel> Args { get; } = [];

    public List<string> Guards { get; } = [];

    public string? ComparisonName { get; set; }

    public List<string>? ParamsLiterals { get; set; }

    public ITypeSymbol? ParamsElementType { get; set; }

    public void AddGuards(IEnumerable<string> guards)
    {
        foreach (string guard in guards)
        {
            if (!Guards.Contains(guard))
            {
                Guards.Add(guard);
            }
        }
    }
}

internal static class RuleArguments
{
    private const string KeyParameter = "__key";

    public static RuleCallParts? Parse(ParserContext context, FluentCall call, ResolvedRule rule)
    {
        var parts = new RuleCallParts();
        IMethodSymbol method = rule.Method;
        int ruleParameters = RuleResolver.RuleArgumentCount(method);
        IParameterSymbol? last = ruleParameters > 0 ? method.Parameters[ruleParameters] : null;
        SeparatedSyntaxList<ArgumentSyntax> arguments = call.Arguments;
        bool expanded = last is { IsParams: true }
            && (arguments.Count != ruleParameters
                || context.SemanticModel.GetTypeInfo(arguments[arguments.Count - 1].Expression, context.CancellationToken).Type is not IArrayTypeSymbol);
        int fixedCount = expanded ? ruleParameters - 1 : ruleParameters;
        bool valid = true;

        foreach (ArgumentSyntax argument in arguments)
        {
            if (argument.NameColon is not null || argument.RefKindKeyword.RawKind != 0)
            {
                context.Report(DiagnosticDescriptors.UnsupportedRuleArgument, argument, DiagnosticFactory.Shorten(argument));
                valid = false;
            }
        }

        if (!valid)
        {
            return null;
        }

        for (int i = 0; i < fixedCount; i++)
        {
            IParameterSymbol parameter = method.Parameters[i + 1];
            string name = Symbols.PascalCase(parameter.Name);
            string? value = parameter.Type.TypeKind == TypeKind.Delegate
                ? Delegate(context, arguments[i].Expression, name, parts)
                : Single(context, arguments[i].Expression, name, parts);
            valid &= value is not null;
        }

        if (expanded && last is not null)
        {
            valid &= ParamsArray(context, call, rule, last, arguments.Skip(fixedCount).ToList(), parts);
        }

        return valid ? parts : null;
    }

    private static string? Delegate(ParserContext context, ExpressionSyntax expression, string name, RuleCallParts parts)
    {
        if (expression is not LambdaExpressionSyntax { ExpressionBody: { } body } lambda
            || Symbols.Only(Lambdas.Parameters(lambda)) is not { } parameter
            || Predicates.UsesInstance(context, body))
        {
            context.Report(DiagnosticDescriptors.UnsupportedRuleArgument, expression, DiagnosticFactory.Shorten(expression));
            return null;
        }

        string? inlined = Lambdas.Inline(context, lambda, body, [KeyParameter], new Scope(parameter.Identifier.ValueText, []));
        if (inlined is null)
        {
            return null;
        }

        string value = "static " + KeyParameter + " => " + inlined;
        parts.CallArguments.Add(value);
        parts.Args.Add(new RuleArgModel(name, Literals.String(DiagnosticFactory.Shorten(lambda))));
        return value;
    }

    private static string? Single(ParserContext context, ExpressionSyntax expression, string name, RuleCallParts parts)
    {
        if (expression is LambdaExpressionSyntax)
        {
            Selector? selector = Selectors.Parse(context, expression);
            if (selector is null)
            {
                context.Report(DiagnosticDescriptors.InvalidSelector, expression, DiagnosticFactory.Shorten(expression));
                return null;
            }

            parts.AddGuards(selector.NullGuards);
            parts.CallArguments.Add(selector.ValueExpression);
            parts.Args.Add(new RuleArgModel(name, Literals.String(selector.MemberPath)));
            parts.ComparisonName ??= selector.MemberPath;
            return selector.ValueExpression;
        }

        if (Constant(context, expression) is { } literal)
        {
            parts.CallArguments.Add(literal);
            parts.Args.Add(new RuleArgModel(name, literal));
            return literal;
        }

        if (StaticMember(context, expression) is { } field)
        {
            parts.CallArguments.Add(field);
            parts.Args.Add(new RuleArgModel(name, field));
            return field;
        }

        context.Report(DiagnosticDescriptors.UnsupportedRuleArgument, expression, DiagnosticFactory.Shorten(expression));
        return null;
    }

    private static bool ParamsArray(ParserContext context, FluentCall call, ResolvedRule rule, IParameterSymbol parameter, List<ArgumentSyntax> arguments, RuleCallParts parts)
    {
        var literals = new List<string>();
        bool valid = true;
        foreach (ArgumentSyntax argument in arguments)
        {
            if (Constant(context, argument.Expression) is { } literal)
            {
                literals.Add(literal);
            }
            else
            {
                context.Report(DiagnosticDescriptors.UnsupportedRuleArgument, argument, DiagnosticFactory.Shorten(argument));
                valid = false;
            }
        }

        ITypeSymbol? elementType = parameter.Type is IArrayTypeSymbol array ? RuleResolver.Substitute(array.ElementType, rule.TypeArguments) : null;
        if (elementType is null && arguments.Count > 0)
        {
            elementType = context.SemanticModel.GetTypeInfo(arguments[0].Expression, context.CancellationToken).Type;
        }

        if (elementType is null or IErrorTypeSymbol)
        {
            context.Report(DiagnosticDescriptors.UnsupportedRuleArgument, call.Invocation.ArgumentList, DiagnosticFactory.Shorten(call.Invocation.ArgumentList));
            return false;
        }

        if (!valid)
        {
            return false;
        }

        string type = elementType.ToDisplayString(Symbols.FullyQualifiedNullable);
        string field = context.AddStaticArg(type + "[]", "new " + type + "[] { " + string.Join(", ", literals) + " }");
        parts.CallArguments.Add(field);
        parts.Args.Add(new RuleArgModel(Symbols.PascalCase(parameter.Name), field));
        parts.ParamsLiterals = literals;
        parts.ParamsElementType = elementType;
        return true;
    }

    private static string? Constant(ParserContext context, ExpressionSyntax expression)
    {
        Optional<object?> constant = context.SemanticModel.GetConstantValue(expression, context.CancellationToken);
        if (!constant.HasValue)
        {
            return null;
        }

        ITypeSymbol? type = context.SemanticModel.GetTypeInfo(expression, context.CancellationToken).Type;
        return Literals.Format(constant.Value, type);
    }

    private static string? StaticMember(ParserContext context, ExpressionSyntax expression)
    {
        ISymbol? symbol;
        string suffix = "";
        if (expression is InvocationExpressionSyntax { ArgumentList.Arguments.Count: 0 } invocation
            && invocation.Expression is IdentifierNameSyntax or MemberAccessExpressionSyntax)
        {
            symbol = Single(context.SemanticModel.GetSymbolInfo(invocation, context.CancellationToken));
            if (symbol is not IMethodSymbol { IsStatic: true, Parameters.IsEmpty: true, ReturnsVoid: false, IsGenericMethod: false })
            {
                return null;
            }

            suffix = "()";
        }
        else if (expression is IdentifierNameSyntax or MemberAccessExpressionSyntax)
        {
            symbol = Single(context.SemanticModel.GetSymbolInfo(expression, context.CancellationToken));
            if (symbol is not (IFieldSymbol { IsStatic: true } or IPropertySymbol { IsStatic: true, IsIndexer: false }))
            {
                return null;
            }
        }
        else
        {
            return null;
        }

        string initializer = symbol.ContainingType.ToDisplayString(Symbols.FullyQualified) + "." + symbol.Name + suffix;
        string type = Symbols.MemberType(symbol).ToDisplayString(Symbols.FullyQualifiedNullable);
        return context.AddStaticArg(type, initializer);
    }

    private static ISymbol? Single(SymbolInfo info) =>
        info.Symbol ?? (info.CandidateSymbols.Length == 1 ? info.CandidateSymbols[0] : null);
}
