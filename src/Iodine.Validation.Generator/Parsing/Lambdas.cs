using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Iodine.Validation.Generator;

internal static class Lambdas
{
    public static ImmutableArray<ParameterSyntax> Parameters(LambdaExpressionSyntax lambda) => lambda switch
    {
        SimpleLambdaExpressionSyntax simple => [simple.Parameter],
        ParenthesizedLambdaExpressionSyntax parenthesized => [.. parenthesized.ParameterList.Parameters],
        _ => [],
    };

    public static string? Inline(
        ParserContext context,
        LambdaExpressionSyntax lambda,
        ExpressionSyntax body,
        ImmutableArray<string> replacements,
        Scope scope)
    {
        ImmutableArray<ParameterSyntax> parameters = Parameters(lambda);
        var renames = new Dictionary<string, string>();
        for (int i = 0; i < parameters.Length; i++)
        {
            string name = parameters[i].Identifier.ValueText;
            if (name != "_")
            {
                renames[name] = replacements[i];
            }
        }

        var rewriter = new InliningRewriter(context, lambda, renames, scope);
        var rewritten = (ExpressionSyntax)rewriter.Visit(body);
        if (rewriter.Capture is { } capture)
        {
            context.Report(DiagnosticDescriptors.LambdaCapturesVariable, capture, capture.Identifier.ValueText);
            return null;
        }

        return "(" + rewritten.ToString().Trim() + ")";
    }

    private sealed class InliningRewriter : CSharpSyntaxRewriter
    {
        private readonly ParserContext _context;
        private readonly LambdaExpressionSyntax _lambda;
        private readonly Dictionary<string, string> _renames;
        private readonly Scope _scope;

        public InliningRewriter(ParserContext context, LambdaExpressionSyntax lambda, Dictionary<string, string> renames, Scope scope)
            : base(visitIntoStructuredTrivia: false)
        {
            _context = context;
            _lambda = lambda;
            _renames = renames;
            _scope = scope;
        }

        public IdentifierNameSyntax? Capture { get; private set; }

        public override SyntaxTrivia VisitTrivia(SyntaxTrivia trivia) =>
            trivia.IsKind(SyntaxKind.SingleLineCommentTrivia)
            || trivia.IsKind(SyntaxKind.MultiLineCommentTrivia)
            || trivia.IsKind(SyntaxKind.EndOfLineTrivia)
            || trivia.IsKind(SyntaxKind.SingleLineDocumentationCommentTrivia)
            || trivia.IsKind(SyntaxKind.MultiLineDocumentationCommentTrivia)
                ? SyntaxFactory.Space
                : base.VisitTrivia(trivia);

        public override SyntaxNode? VisitIdentifierName(IdentifierNameSyntax node)
        {
            if (IsMemberName(node))
            {
                return node;
            }

            string name = node.Identifier.ValueText;
            ISymbol? symbol = _context.SemanticModel.GetSymbolInfo(node, _context.CancellationToken).Symbol;
            switch (symbol)
            {
                case IParameterSymbol parameter when DeclaredInLambda(parameter):
                    return IsOwnParameter(parameter) && _renames.TryGetValue(name, out string? own) ? Rename(node, own) : node;
                case IParameterSymbol when Symbols.IsPrimaryParameter(symbol, _context.Validator):
                    return node;
                case IParameterSymbol or ILocalSymbol or IRangeVariableSymbol when !DeclaredInLambda(symbol):
                    Capture ??= node;
                    return node;
                case null when !IsShadowed(node, name):
                    if (_renames.TryGetValue(name, out string? replacement))
                    {
                        return Rename(node, replacement);
                    }

                    if (_scope.OuterNames.Contains(name))
                    {
                        Capture ??= node;
                    }

                    return node;
                default:
                    return node;
            }
        }

        private static IdentifierNameSyntax Rename(IdentifierNameSyntax node, string replacement) =>
            SyntaxFactory.IdentifierName(replacement).WithTriviaFrom(node);

        private static bool IsMemberName(IdentifierNameSyntax node) => node.Parent switch
        {
            MemberAccessExpressionSyntax access => access.Name == node,
            MemberBindingExpressionSyntax binding => binding.Name == node,
            QualifiedNameSyntax qualified => qualified.Right == node,
            AliasQualifiedNameSyntax alias => alias.Name == node,
            NameColonSyntax or NameEqualsSyntax => true,
            _ => false,
        };

        private bool DeclaredInLambda(ISymbol symbol) =>
            symbol.Locations.Any(l => l.IsInSource && l.SourceTree == _lambda.SyntaxTree && _lambda.Span.Contains(l.SourceSpan));

        private bool IsOwnParameter(IParameterSymbol parameter) =>
            Parameters(_lambda).Any(p => parameter.Locations.Any(l => l.SourceSpan == p.Identifier.Span));

        private bool IsShadowed(SyntaxNode node, string name)
        {
            for (SyntaxNode? n = node.Parent; n is not null && n != _lambda; n = n.Parent)
            {
                if (n is LambdaExpressionSyntax inner && Parameters(inner).Any(p => p.Identifier.ValueText == name))
                {
                    return true;
                }
            }

            return false;
        }
    }
}

internal sealed class Scope
{
    public Scope(string parameterName, ImmutableHashSet<string> outerNames)
    {
        ParameterName = parameterName;
        OuterNames = outerNames;
    }

    public string ParameterName { get; }

    public ImmutableHashSet<string> OuterNames { get; }

    public Scope Enter(string parameterName) => new(parameterName, OuterNames.Add(parameterName));
}
