using System.Collections.Generic;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Iodine.Validation.Generator;

internal static class BodyParser
{
    public static ImmutableArray<RuleNodeModel> ParseBody(ParserContext context, BlockSyntax? block, ExpressionSyntax? expression, Scope scope)
    {
        var nodes = ImmutableArray.CreateBuilder<RuleNodeModel>();
        var cases = new CaseGroup();
        if (expression is not null)
        {
            ParseExpression(context, expression, scope, nodes, cases);
        }

        if (block is not null)
        {
            foreach (StatementSyntax statement in block.Statements)
            {
                context.CancellationToken.ThrowIfCancellationRequested();
                switch (statement)
                {
                    case ExpressionStatementSyntax expressionStatement:
                        ParseExpression(context, expressionStatement.Expression, scope, nodes, cases);
                        break;
                    case EmptyStatementSyntax:
                        break;
                    default:
                        cases.Close(nodes);
                        context.Report(DiagnosticDescriptors.UnsupportedStatement, statement, DiagnosticFactory.Shorten(statement));
                        break;
                }
            }
        }

        cases.Close(nodes);
        return nodes.ToImmutable();
    }

    private static void ParseExpression(ParserContext context, ExpressionSyntax expression, Scope scope, ImmutableArray<RuleNodeModel>.Builder nodes, CaseGroup cases)
    {
        List<FluentCall>? calls = FluentCall.Decompose(expression, scope.ParameterName);
        if (calls is null)
        {
            cases.Close(nodes);
            context.Report(DiagnosticDescriptors.NotARuleSetCall, expression, DiagnosticFactory.Shorten(expression), scope.ParameterName);
            return;
        }

        FluentCall root = calls[0];
        if (root.Name == "Case" && calls.Count == 1)
        {
            cases.Add(context, root, scope);
            return;
        }

        cases.Close(nodes);

        if (root.Name == "IncludeDataAnnotations" && calls.Count == 1 && root.Arguments.Count == 0)
        {
            nodes.AddRange(DataAnnotations.Lower(context, root));
            return;
        }

        if (root.Name == "OneOf")
        {
            nodes.AddRange(OneOfParser.Parse(context, calls, scope));
            return;
        }

        RuleNodeModel? node = root.Name switch
        {
            "RuleFor" or "RuleForEach" or "RuleForEachValue" => ChainParser.ParseProperty(context, calls, scope),
            "Must" => ChainParser.ParseObject(context, calls, scope),
            "MustAsync" => AsyncObjectRule(context, root),
            "Parallel" when calls.Count == 1 => Parallel(context, root, scope),
            "When" or "Unless" when calls.Count == 1 => Condition(context, root, scope),
            "RuleSet" when calls.Count == 1 => RuleSet(context, root, scope),
            "Include" when calls.Count == 1 => Include(context, root),
            _ => Unsupported(context, expression, scope),
        };

        if (node is not null)
        {
            nodes.Add(node);
        }
    }

    private static RuleNodeModel? AsyncObjectRule(ParserContext context, FluentCall call)
    {
        context.Report(DiagnosticDescriptors.AsyncObjectRule, call.NameSyntax, DiagnosticFactory.Shorten(call.Invocation));
        return null;
    }

    private static RuleNodeModel? Parallel(ParserContext context, FluentCall call, Scope scope)
    {
        ExpressionSyntax? argument = call.Arguments.Count == 1 ? call.Arguments[0].Expression : null;
        if (argument is not LambdaExpressionSyntax lambda || Symbols.Only(Lambdas.Parameters(lambda)) is not { } parameter)
        {
            context.Report(DiagnosticDescriptors.RuleBlockMustBeLambda, (SyntaxNode?)argument ?? call.Invocation, call.Name);
            return null;
        }

        Scope inner = scope.Enter(parameter.Identifier.ValueText);
        var expressions = new List<ExpressionSyntax>();
        if (lambda.ExpressionBody is { } body)
        {
            expressions.Add(body);
        }

        if (lambda.Block is { } block)
        {
            foreach (StatementSyntax statement in block.Statements)
            {
                switch (statement)
                {
                    case ExpressionStatementSyntax expressionStatement:
                        expressions.Add(expressionStatement.Expression);
                        break;
                    case EmptyStatementSyntax:
                        break;
                    default:
                        context.Report(DiagnosticDescriptors.UnsupportedStatement, statement, DiagnosticFactory.Shorten(statement));
                        break;
                }
            }
        }

        bool outer = context.InParallel;
        context.InParallel = true;
        var chains = ImmutableArray.CreateBuilder<RuleNodeModel>();
        foreach (ExpressionSyntax expression in expressions)
        {
            List<FluentCall>? calls = FluentCall.Decompose(expression, inner.ParameterName);
            if (calls is null || calls[0].Name is not ("RuleFor" or "RuleForEach" or "RuleForEachValue"))
            {
                context.Report(DiagnosticDescriptors.ParallelBlockStatement, expression, DiagnosticFactory.Shorten(expression));
                continue;
            }

            if (ChainParser.ParseProperty(context, calls, inner) is { } chain)
            {
                chains.Add(chain);
            }
        }

        context.InParallel = outer;
        if (!AsyncShape.MayBeAsync(chains) && chains.Count > 0)
        {
            context.Report(DiagnosticDescriptors.ParallelWithoutAsyncRules, call.NameSyntax, "Parallel");
        }

        return new RuleNodeModel(RuleNodeKind.Parallel, null, null, null, null, null, new EquatableArray<RuleNodeModel>(chains.ToImmutable()));
    }

    private static RuleNodeModel? Unsupported(ParserContext context, ExpressionSyntax expression, Scope scope)
    {
        context.Report(DiagnosticDescriptors.NotARuleSetCall, expression, DiagnosticFactory.Shorten(expression), scope.ParameterName);
        return null;
    }

    private static RuleNodeModel? Condition(ParserContext context, FluentCall call, Scope scope)
    {
        if (call.Arguments.Count != 2)
        {
            context.Report(DiagnosticDescriptors.InvalidPredicate, call.Invocation, call.Name, "1");
            return null;
        }


        string? condition = LowerCondition(context, call, scope);
        ImmutableArray<RuleNodeModel>? children = Block(context, call, call.Arguments[1].Expression, scope);
        if (condition is null || children is null)
        {
            return null;
        }

        string combined = call.Name == "When" ? condition : "!" + condition;
        return new RuleNodeModel(RuleNodeKind.Condition, null, null, combined, null, null, new EquatableArray<RuleNodeModel>(children.Value));
    }

    private static string? LowerCondition(ParserContext context, FluentCall call, Scope scope)
    {
        ExpressionSyntax predicate = call.Arguments[0].Expression;
        return predicate switch
        {
            LambdaExpressionSyntax lambda => LambdaCondition(context, call, lambda, scope),
            IdentifierNameSyntax or GenericNameSyntax or MemberAccessExpressionSyntax => MethodGroupCondition(context, call, predicate),
            _ => InvalidCondition(context, call, predicate),
        };
    }

    private static string? LambdaCondition(ParserContext context, FluentCall call, LambdaExpressionSyntax lambda, Scope scope)
    {
        if (lambda.ExpressionBody is not { } body)
        {
            context.Report(DiagnosticDescriptors.LambdaMustHaveExpressionBody, lambda, call.Name);
            return null;
        }

        return Lambdas.Parameters(lambda).Length == 1
            ? Lambdas.Inline(context, lambda, body, [Selectors.Instance], scope)
            : InvalidCondition(context, call, lambda);
    }

    private static string? MethodGroupCondition(ParserContext context, FluentCall call, ExpressionSyntax predicate) =>
        Predicates.LowerMethodGroup(context, call, predicate, PredicateKind.Instance);

    private static string? InvalidCondition(ParserContext context, FluentCall call, SyntaxNode node)
    {
        context.Report(DiagnosticDescriptors.InvalidPredicate, node, call.Name, "1");
        return null;
    }

    private static RuleNodeModel? RuleSet(ParserContext context, FluentCall call, Scope scope)
    {
        if (call.Arguments.Count != 2)
        {
            context.Report(DiagnosticDescriptors.InvalidRuleSetName, call.Invocation.ArgumentList, DiagnosticFactory.Shorten(call.Invocation.ArgumentList));
            return null;
        }

        if (context.InChainCase)
        {
            context.Report(DiagnosticDescriptors.RuleSetInChainCase, call.NameSyntax);
        }

        ExpressionSyntax setExpression = call.Arguments[0].Expression;
        string? name = Children.SetName(setExpression);
        if (name is null)
        {
            context.Report(DiagnosticDescriptors.InvalidRuleSetName, setExpression, DiagnosticFactory.Shorten(setExpression));
        }
        else
        {
            context.AddSetName(name);
        }

        ImmutableArray<RuleNodeModel>? children = Block(context, call, call.Arguments[1].Expression, scope);
        if (name is null || children is null || context.InChainCase)
        {
            return null;
        }

        return new RuleNodeModel(RuleNodeKind.RuleSet, null, null, null, name, null, new EquatableArray<RuleNodeModel>(children.Value));
    }

    private static RuleNodeModel? Include(ParserContext context, FluentCall call)
    {
        ChildModel? include = Children.Resolve(context, call, null);
        return include is null ? null : new RuleNodeModel(RuleNodeKind.Include, null, null, null, null, include, default);
    }

    internal static ImmutableArray<RuleNodeModel>? Block(ParserContext context, FluentCall call, ExpressionSyntax argument, Scope scope)
    {
        if (argument is not LambdaExpressionSyntax lambda || Symbols.Only(Lambdas.Parameters(lambda)) is not { } parameter)
        {
            context.Report(DiagnosticDescriptors.RuleBlockMustBeLambda, argument, call.Name);
            return null;
        }

        return ParseBody(context, lambda.Block, lambda.ExpressionBody, scope.Enter(parameter.Identifier.ValueText));
    }

    private sealed class CaseGroup
    {
        private CaseSwitchParser? _parser;
        private bool _closed;

        public void Add(ParserContext context, FluentCall call, Scope scope)
        {
            if (_parser is null)
            {
                if (_closed)
                {
                    context.Report(DiagnosticDescriptors.CasesNotContiguous, call.NameSyntax);
                }

                _parser = new CaseSwitchParser(context, context.ModelType, inChain: false);
            }

            _parser.Add(call, scope);
        }

        public void Close(ImmutableArray<RuleNodeModel>.Builder nodes)
        {
            if (_parser is null)
            {
                return;
            }

            if (_parser.Build() is { } cases)
            {
                nodes.Add(new RuleNodeModel(RuleNodeKind.Cases, null, null, null, null, null, default, cases));
            }

            _parser = null;
            _closed = true;
        }
    }
}
