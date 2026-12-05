using System;
using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Iodine.Validation.Generator;

internal static class Literals
{
    public static string String(string value) => SymbolDisplay.FormatLiteral(value, quote: true);

    public static string? Format(object? value, ITypeSymbol? type)
    {
        if (value is null)
        {
            return "null";
        }

        if (type is { TypeKind: TypeKind.Enum })
        {
            return Number(value) is { } number ? "((" + type.ToDisplayString(Symbols.FullyQualified) + ")(" + number + "))" : null;
        }

        return value switch
        {
            string s => String(s),
            char c => SymbolDisplay.FormatLiteral(c, quote: true),
            bool b => b ? "true" : "false",
            _ => Number(value),
        };
    }

    private static string? Number(object value) => value switch
    {
        int i => i.ToString(CultureInfo.InvariantCulture),
        uint u => u.ToString(CultureInfo.InvariantCulture) + "U",
        long l => l.ToString(CultureInfo.InvariantCulture) + "L",
        ulong ul => ul.ToString(CultureInfo.InvariantCulture) + "UL",
        short s => "((short)(" + s.ToString(CultureInfo.InvariantCulture) + "))",
        ushort us => "((ushort)(" + us.ToString(CultureInfo.InvariantCulture) + "))",
        byte b => "((byte)(" + b.ToString(CultureInfo.InvariantCulture) + "))",
        sbyte sb => "((sbyte)(" + sb.ToString(CultureInfo.InvariantCulture) + "))",
        float f => Float(f),
        double d => Double(d),
        decimal m => m.ToString(CultureInfo.InvariantCulture) + "M",
        _ => null,
    };

    private static string Float(float value) =>
        float.IsNaN(value) ? "float.NaN"
        : float.IsPositiveInfinity(value) ? "float.PositiveInfinity"
        : float.IsNegativeInfinity(value) ? "float.NegativeInfinity"
        : value.ToString("R", CultureInfo.InvariantCulture) + "F";

    private static string Double(double value) =>
        double.IsNaN(value) ? "double.NaN"
        : double.IsPositiveInfinity(value) ? "double.PositiveInfinity"
        : double.IsNegativeInfinity(value) ? "double.NegativeInfinity"
        : value.ToString("R", CultureInfo.InvariantCulture) + "D";

    public static ulong Bits(object value) => value switch
    {
        sbyte or short or int or long => unchecked((ulong)Convert.ToInt64(value, CultureInfo.InvariantCulture)),
        _ => Convert.ToUInt64(value, CultureInfo.InvariantCulture),
    };
}
