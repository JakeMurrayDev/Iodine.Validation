using System.Collections.Generic;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Iodine.Validation.Generator;

internal static class EnumNameCheck
{
    public static bool IsBuiltIn(IMethodSymbol rule) =>
        rule.Name == "IsEnumName"
        && rule.ContainingType.ToDisplayString() == "Iodine.Validation.EnumRules";

    public static string? FailureCondition(ParserContext context, FluentCall call, string target)
    {
        if (call.Arguments.Count is < 1 or > 2)
        {
            return null;
        }

        ExpressionSyntax typeArgument = call.Arguments[0].Expression;
        if (typeArgument is not TypeOfExpressionSyntax typeOf
            || context.SemanticModel.GetTypeInfo(typeOf.Type, context.CancellationToken).Type is not { TypeKind: TypeKind.Enum } enumType)
        {
            context.Report(DiagnosticDescriptors.EnumNameNeedsEnumType, typeArgument, typeArgument.ToString());
            return null;
        }

        bool isCaseSensitive = true;
        if (call.Arguments.Count == 2)
        {
            ExpressionSyntax flag = call.Arguments[1].Expression;
            if (context.SemanticModel.GetConstantValue(flag, context.CancellationToken) is not { HasValue: true, Value: bool value })
            {
                context.Report(DiagnosticDescriptors.UnsupportedRuleArgument, flag, flag.ToString());
                return null;
            }

            isCaseSensitive = value;
        }

        if (isCaseSensitive)
        {
            var names = new List<string>();
            foreach (ISymbol member in enumType.GetMembers())
            {
                if (member is IFieldSymbol { HasConstantValue: true })
                {
                    names.Add(CodeWriter.Literal(member.Name));
                }
            }

            return names.Count == 0
                ? "(" + Selectors.Value + " is not null)"
                : "(" + Selectors.Value + " is not (null or " + string.Join(" or ", names) + "))";
        }

        return "!" + target + "<" + enumType.ToDisplayString(Symbols.FullyQualified) + ">(" + Selectors.Value + ", false)";
    }
}
