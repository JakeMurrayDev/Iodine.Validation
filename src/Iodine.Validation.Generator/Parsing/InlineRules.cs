using System.Collections.Generic;
using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Iodine.Validation.Generator;

internal static class InlineRules
{
    public static bool IsBuiltInRuleType(IMethodSymbol method) =>
        method.ContainingType.ToDisplayString() is
            "Iodine.Validation.PresenceRules"
            or "Iodine.Validation.StringRules"
            or "Iodine.Validation.ComparisonRules"
            or "Iodine.Validation.CollectionRules"
            or "Iodine.Validation.NumberRules"
            or "Iodine.Validation.SetRules"
            or "Iodine.Validation.EnumRules";

    public static string? TryInline(
        ParserContext context,
        FluentCall call,
        ResolvedRule rule,
        ITypeSymbol valueType,
        RuleCallParts parts)
    {
        if (parts.Guards.Count != 0)
        {
            return null;
        }

        string owner = rule.Method.ContainingType.ToDisplayString();
        string name = rule.Method.Name;

        return owner switch
        {
            "Iodine.Validation.PresenceRules" => TryInlinePresence(name, valueType),
            "Iodine.Validation.StringRules" => TryInlineString(context, call, name),
            "Iodine.Validation.CollectionRules" => TryInlineCollection(name, valueType, parts),
            "Iodine.Validation.ComparisonRules" => TryInlineComparison(context, call, name, valueType, parts),
            "Iodine.Validation.SetRules" => TryInlineSet(name, valueType, parts),
            _ => null,
        };
    }

    private static string? TryInlinePresence(string name, ITypeSymbol valueType)
    {
        switch (name)
        {
            case "NotNull" when Symbols.CanBeNull(valueType):
                return Selectors.Value + " is null";
            case "Null" when Symbols.CanBeNull(valueType):
                return Selectors.Value + " is not null";
            case "NotEmpty" when CountProperty(valueType) is { } prop:
                return "(" + Selectors.Value + " is null || " + Selectors.Value + "." + prop + " == 0)";
            case "Empty" when CountProperty(valueType) is { } prop:
                return "(" + Selectors.Value + " is not null && " + Selectors.Value + "." + prop + " != 0)";
            default:
                return null;
        }
    }

    private static string? TryInlineString(ParserContext context, FluentCall call, string name)
    {
        switch (name)
        {
            case "MaximumLength" when call.Arguments.Count == 1
                && TryGetIntConstant(context, call.Arguments[0].Expression, out int max):
                return "(" + Selectors.Value + " is not null && " + Selectors.Value + ".Length > " + FormatInt(max) + ")";

            case "MinimumLength" when call.Arguments.Count == 1
                && TryGetIntConstant(context, call.Arguments[0].Expression, out int min):
                return "(" + Selectors.Value + " is not null && " + Selectors.Value + ".Length < " + FormatInt(min) + ")";

            case "Length" when call.Arguments.Count == 2
                && TryGetIntConstant(context, call.Arguments[0].Expression, out int minLen)
                && TryGetIntConstant(context, call.Arguments[1].Expression, out int maxLen):
                if (minLen == 0 && maxLen >= 0)
                {
                    return "(" + Selectors.Value + " is not null && (uint)" + Selectors.Value + ".Length > " + ((uint)maxLen).ToString(CultureInfo.InvariantCulture) + "U)";
                }

                if (minLen > 0 && maxLen >= minLen)
                {
                    uint range = (uint)(maxLen - minLen);
                    return "(" + Selectors.Value + " is not null && unchecked((uint)(" + Selectors.Value + ".Length - " + FormatInt(minLen) + ")) > " + range.ToString(CultureInfo.InvariantCulture) + "U)";
                }

                return "(" + Selectors.Value + " is not null && (" + Selectors.Value + ".Length < " + FormatInt(minLen) + " || " + Selectors.Value + ".Length > " + FormatInt(maxLen) + "))";

            default:
                return null;
        }
    }

    private static string? TryInlineCollection(string name, ITypeSymbol valueType, RuleCallParts parts)
    {
        if (CountProperty(valueType) is not { } prop)
        {
            return null;
        }

        switch (name)
        {
            case "MinCount" when parts.CallArguments.Count == 2:
                return "(" + Selectors.Value + " is not null && " + Selectors.Value + "." + prop + " < " + parts.CallArguments[1] + ")";

            case "MaxCount" when parts.CallArguments.Count == 2:
                return "(" + Selectors.Value + " is not null && " + Selectors.Value + "." + prop + " > " + parts.CallArguments[1] + ")";

            case "Count" when parts.CallArguments.Count == 3:
                return "(" + Selectors.Value + " is not null && (" + Selectors.Value + "." + prop + " < " + parts.CallArguments[1] + " || " + Selectors.Value + "." + prop + " > " + parts.CallArguments[2] + "))";

            default:
                return null;
        }
    }

    private static string? TryInlineComparison(
        ParserContext context,
        FluentCall call,
        string name,
        ITypeSymbol valueType,
        RuleCallParts parts)
    {
        if (name is "Equal" or "NotEqual")
        {
            if (parts.CallArguments.Count == 2 && (valueType.SpecialType == SpecialType.System_String || IsExactNumeric(valueType)))
            {
                string op = name == "Equal" ? " != " : " == ";
                return "(" + Selectors.Value + op + parts.CallArguments[1] + ")";
            }

            return null;
        }

        bool nullableValue = Symbols.IsNullableValueType(valueType);
        ITypeSymbol underlying = nullableValue ? ((INamedTypeSymbol)valueType).TypeArguments[0] : valueType;
        if (!IsExactNumeric(underlying))
        {
            return null;
        }

        for (int i = 0; i < call.Arguments.Count; i++)
        {
            ITypeSymbol? argType = context.SemanticModel.GetTypeInfo(call.Arguments[i].Expression, context.CancellationToken).Type;
            if (argType is null || Symbols.IsNullableValueType(argType) || !SymbolEqualityComparer.Default.Equals(argType, underlying))
            {
                return null;
            }
        }

        string val = nullableValue ? Selectors.Value + ".GetValueOrDefault()" : Selectors.Value;
        string? core = name switch
        {
            "GreaterThan" when parts.CallArguments.Count == 2 => val + " <= " + parts.CallArguments[1],
            "GreaterThanOrEqual" when parts.CallArguments.Count == 2 => val + " < " + parts.CallArguments[1],
            "LessThan" when parts.CallArguments.Count == 2 => val + " >= " + parts.CallArguments[1],
            "LessThanOrEqual" when parts.CallArguments.Count == 2 => val + " > " + parts.CallArguments[1],
            "InclusiveBetween" when parts.CallArguments.Count == 3 => TryInlineInclusiveBetween(context, call, underlying, val, parts),
            "ExclusiveBetween" when parts.CallArguments.Count == 3 => "(" + val + " <= " + parts.CallArguments[1] + " || " + val + " >= " + parts.CallArguments[2] + ")",
            _ => null,
        };

        if (core is null)
        {
            return null;
        }

        return nullableValue
            ? "(" + Selectors.Value + ".HasValue && (" + core + "))"
            : "(" + core + ")";
    }

    private static string TryInlineInclusiveBetween(
        ParserContext context,
        FluentCall call,
        ITypeSymbol underlying,
        string val,
        RuleCallParts parts)
    {
        if (underlying.SpecialType == SpecialType.System_Int32
            && call.Arguments.Count == 2
            && TryGetIntConstant(context, call.Arguments[0].Expression, out int from)
            && TryGetIntConstant(context, call.Arguments[1].Expression, out int to)
            && to >= from)
        {
            long diff = (long)to - from;
            if (from == 0)
            {
                return "(uint)" + val + " > " + ((uint)to).ToString(CultureInfo.InvariantCulture) + "U";
            }

            if (diff < uint.MaxValue)
            {
                return "unchecked((uint)(" + val + " - (" + FormatInt(from) + "))) > " + ((uint)diff).ToString(CultureInfo.InvariantCulture) + "U";
            }
        }

        return "(" + val + " < " + parts.CallArguments[1] + " || " + val + " > " + parts.CallArguments[2] + ")";
    }

    private static string? TryInlineSet(string name, ITypeSymbol valueType, RuleCallParts parts)
    {
        if (name is not ("In" or "NotIn")
            || parts.ParamsLiterals is not { Count: > 0 } literals
            || parts.ParamsElementType is not { } elementType
            || !IsPatternConstantType(elementType))
        {
            return null;
        }

        ITypeSymbol underlyingValue = Symbols.IsNullableValueType(valueType)
            ? ((INamedTypeSymbol)valueType).TypeArguments[0]
            : valueType;
        if (!SymbolEqualityComparer.Default.Equals(underlyingValue, elementType))
        {
            return null;
        }

        var unique = new List<string>(literals.Count);
        var seen = new HashSet<string>(System.StringComparer.Ordinal);
        foreach (string literal in literals)
        {
            if (literal == "null")
            {
                return null;
            }

            if (seen.Add(literal))
            {
                unique.Add(literal);
            }
        }

        string pattern = string.Join(" or ", unique);
        if (name == "In")
        {
            return Symbols.CanBeNull(valueType)
                ? "(" + Selectors.Value + " is not (null or " + pattern + "))"
                : "(" + Selectors.Value + " is not (" + pattern + "))";
        }

        return "(" + Selectors.Value + " is (" + pattern + "))";
    }

    private static string? CountProperty(ITypeSymbol type)
    {
        if (type is IArrayTypeSymbol { IsSZArray: true })
        {
            return "Length";
        }

        if (type is INamedTypeSymbol named)
        {
            if (Symbols.Is(named, Symbols.List))
            {
                return "Count";
            }

            if (named.TypeKind == TypeKind.Interface
                && named.OriginalDefinition.SpecialType is
                    SpecialType.System_Collections_Generic_ICollection_T
                    or SpecialType.System_Collections_Generic_IReadOnlyCollection_T
                    or SpecialType.System_Collections_Generic_IList_T
                    or SpecialType.System_Collections_Generic_IReadOnlyList_T)
            {
                return "Count";
            }
        }

        return null;
    }

    private static bool IsExactNumeric(ITypeSymbol type) => type.SpecialType is
        SpecialType.System_SByte
        or SpecialType.System_Byte
        or SpecialType.System_Int16
        or SpecialType.System_UInt16
        or SpecialType.System_Int32
        or SpecialType.System_UInt32
        or SpecialType.System_Int64
        or SpecialType.System_UInt64
        or SpecialType.System_Char
        or SpecialType.System_Decimal;

    private static bool IsPatternConstantType(ITypeSymbol type) =>
        type.SpecialType is
            SpecialType.System_String
            or SpecialType.System_Char
            or SpecialType.System_SByte
            or SpecialType.System_Byte
            or SpecialType.System_Int16
            or SpecialType.System_UInt16
            or SpecialType.System_Int32
            or SpecialType.System_UInt32
            or SpecialType.System_Int64
            or SpecialType.System_UInt64
        || type.TypeKind == TypeKind.Enum;

    private static bool TryGetIntConstant(ParserContext context, ExpressionSyntax expression, out int value)
    {
        if (context.SemanticModel.GetConstantValue(expression, context.CancellationToken) is { HasValue: true, Value: int intValue })
        {
            value = intValue;
            return true;
        }

        value = 0;
        return false;
    }

    private static string FormatInt(int value) => value.ToString(CultureInfo.InvariantCulture);
}
