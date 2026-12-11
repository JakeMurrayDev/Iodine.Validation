using System.Collections.Generic;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Iodine.Validation.Generator;

internal sealed record Selector(
    string ValueExpression,
    ImmutableArray<string> NullGuards,
    ITypeSymbol Type,
    string MemberPath,
    string KeyPath,
    string Path,
    string DisplayName,
    ISymbol Member,
    string? PresenceExpression,
    string OwnerExpression);

internal static class Selectors
{
    public const string Instance = "__instance";
    public const string Value = "__value";
    public const string CancellationToken = "__cancellationToken";

    public static Selector? Parse(ParserContext context, ExpressionSyntax expression)
    {
        if (expression is not LambdaExpressionSyntax { ExpressionBody: { } body } lambda
            || Symbols.Only(Lambdas.Parameters(lambda)) is not { } parameter)
        {
            return null;
        }

        var names = new List<string>();
        ExpressionSyntax current = Unwrap(body);
        while (current is MemberAccessExpressionSyntax { RawKind: (int)SyntaxKind.SimpleMemberAccessExpression, Name: IdentifierNameSyntax name } access)
        {
            names.Insert(0, name.Identifier.ValueText);
            current = Unwrap(access.Expression);
        }

        if (names.Count == 0 || current is not IdentifierNameSyntax root || root.Identifier.ValueText != parameter.Identifier.ValueText)
        {
            return null;
        }

        ITypeSymbol type = context.ModelType;
        string expressionText = Instance;
        var guards = ImmutableArray.CreateBuilder<string>();
        var memberPath = new List<string>();
        var path = new List<string>();
        ISymbol? last = null;
        string? presence = null;
        string owner = Instance;

        for (int i = 0; i < names.Count; i++)
        {
            if (i > 0 && Symbols.CanBeNull(type))
            {
                guards.Add(expressionText);
            }

            bool nullableValue = Symbols.IsNullableValueType(type) && names[i] == "Value";
            ISymbol? member = Symbols.FindMember(type, names[i]);
            if (member is null)
            {
                return null;
            }

            presence = nullableValue ? presence : ProtoSymbols.PresenceProperty(member) is { } has ? expressionText + "." + CodeWriter.Identifier(has) : null;
            if (!nullableValue)
            {
                owner = expressionText;
            }

            expressionText += "." + CodeWriter.Identifier(names[i]);
            type = Symbols.MemberType(member);
            if (!nullableValue)
            {
                memberPath.Add(member.Name);
                path.Add(context.Settings.SegmentName(member));
                last = member;
            }
        }

        if (last is null)
        {
            return null;
        }

        string displayName = Symbols.NamedString(Symbols.Attribute(last, Symbols.Display), "Name") ?? last.Name;

        return new Selector(
            expressionText,
            guards.ToImmutable(),
            type,
            string.Join(".", memberPath),
            string.Join("_", memberPath),
            string.Join(".", path),
            displayName,
            last,
            presence,
            owner);
    }

    private static ExpressionSyntax Unwrap(ExpressionSyntax expression)
    {
        while (true)
        {
            switch (expression)
            {
                case ParenthesizedExpressionSyntax parenthesized:
                    expression = parenthesized.Expression;
                    break;
                case PostfixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.SuppressNullableWarningExpression } suppressed:
                    expression = suppressed.Operand;
                    break;
                default:
                    return expression;
            }
        }
    }
}
