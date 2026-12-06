using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Microsoft.CodeAnalysis;

namespace Iodine.Validation.Generator;

internal static class EnumCheck
{
    public const string RuleName = "IsInEnum";

    public static bool IsBuiltIn(IMethodSymbol rule) =>
        rule.Name == RuleName
        && rule.ContainingNamespace.ToDisplayString() is var ns
        && (ns == "Iodine.Validation" || ns.StartsWith("Iodine.Validation.", System.StringComparison.Ordinal));

    public static string? FailureCondition(ITypeSymbol type)
    {
        bool nullable = Symbols.IsNullableValueType(type);
        ITypeSymbol enumType = nullable ? ((INamedTypeSymbol)type).TypeArguments[0] : type;
        if (enumType.TypeKind != TypeKind.Enum)
        {
            return null;
        }

        List<IFieldSymbol> members = [.. enumType.GetMembers().OfType<IFieldSymbol>().Where(static f => f.HasConstantValue)];
        string value = Selectors.Value;

        if (Symbols.HasAttribute(enumType, Symbols.Flags))
        {
            string check = FlagsFailureCondition(members, "unchecked((ulong)" + (nullable ? value + ".Value" : value) + ")");
            return nullable ? value + " is not null && (" + check + ")" : check;
        }

        var seen = new HashSet<ulong>();
        var names = new List<string>();
        string enumName = enumType.ToDisplayString(Symbols.FullyQualified);
        foreach (IFieldSymbol member in members)
        {
            if (seen.Add(Literals.Bits(member.ConstantValue!)))
            {
                names.Add(enumName + "." + member.Name);
            }
        }

        if (names.Count == 0)
        {
            return nullable ? value + " is not null" : "true";
        }

        string pattern = string.Join(" or ", names);
        return nullable ? "!(" + value + " is null or " + pattern + ")" : "!(" + value + " is " + pattern + ")";
    }

    private static string FlagsFailureCondition(List<IFieldSymbol> members, string bits)
    {
        bool hasZero = false;
        var values = new List<ulong>();
        foreach (IFieldSymbol member in members)
        {
            ulong v = Literals.Bits(member.ConstantValue!);
            if (v == 0)
            {
                hasZero = true;
            }
            else if (!values.Contains(v))
            {
                values.Add(v);
            }
        }

        ulong mask = 0;
        ulong singleBits = 0;
        foreach (ulong v in values)
        {
            mask |= v;
            if ((v & (v - 1)) == 0)
            {
                singleBits |= v;
            }
        }

        string zero = hasZero ? "" : bits + " == 0UL || ";
        if ((mask & ~singleBits) == 0)
        {
            return zero + "(" + bits + " & " + (~mask).ToString(CultureInfo.InvariantCulture) + "UL) != 0UL";
        }

        IEnumerable<string> terms = values.Select(v =>
        {
            string m = v.ToString(CultureInfo.InvariantCulture) + "UL";
            return "((" + m + " & ~" + bits + ") == 0UL ? " + m + " : 0UL)";
        });
        return zero + "(" + string.Join(" | ", terms) + ") != " + bits;
    }
}
