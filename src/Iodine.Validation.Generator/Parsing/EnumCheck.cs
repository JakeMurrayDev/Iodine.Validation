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
            ulong mask = 0;
            foreach (IFieldSymbol member in members)
            {
                mask |= Literals.Bits(member.ConstantValue!);
            }

            string check = "(unchecked((ulong)" + (nullable ? value + ".Value" : value) + ") & " + (~mask).ToString(CultureInfo.InvariantCulture) + "UL) != 0UL";
            return nullable ? value + " is not null && " + check : check;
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
}
