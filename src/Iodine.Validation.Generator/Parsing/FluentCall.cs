using System.Collections.Generic;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Iodine.Validation.Generator;

internal sealed class FluentCall
{
    private FluentCall(InvocationExpressionSyntax invocation, SimpleNameSyntax name)
    {
        Invocation = invocation;
        NameSyntax = name;
    }

    public InvocationExpressionSyntax Invocation { get; }

    public SimpleNameSyntax NameSyntax { get; }

    public string Name => NameSyntax.Identifier.ValueText;

    public SeparatedSyntaxList<ArgumentSyntax> Arguments => Invocation.ArgumentList.Arguments;

    public SeparatedSyntaxList<TypeSyntax> TypeArguments =>
        NameSyntax is GenericNameSyntax generic ? generic.TypeArgumentList.Arguments : default;

    public Location NameLocation => NameSyntax.GetLocation();

    public static List<FluentCall>? Decompose(ExpressionSyntax expression, string root)
    {
        var calls = new List<FluentCall>();
        ExpressionSyntax current = expression;
        while (current is InvocationExpressionSyntax
               {
                   Expression: MemberAccessExpressionSyntax { RawKind: (int)SyntaxKind.SimpleMemberAccessExpression } access,
               } invocation)
        {
            calls.Insert(0, new FluentCall(invocation, access.Name));
            current = access.Expression;
        }

        return calls.Count > 0 && current is IdentifierNameSyntax identifier && identifier.Identifier.ValueText == root ? calls : null;
    }
}
