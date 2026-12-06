using System;
using System.Globalization;
using Microsoft.CodeAnalysis;

namespace Iodine.Validation.Generator;

internal static class Numbers
{
    public static object? Convert(object value, SpecialType target, int saturate)
    {
        double number = System.Convert.ToDouble(value, CultureInfo.InvariantCulture);
        if (saturate != 0 && Saturated(target, number, saturate) is { } limit)
        {
            return limit;
        }

        bool whole = !double.IsNaN(number) && !double.IsInfinity(number) && Math.Floor(number) == number;
        switch (target)
        {
            case SpecialType.System_Double:
                return number;
            case SpecialType.System_Single:
                float single = (float)number;
                return (double)single == number || (double.IsInfinity(number) && float.IsInfinity(single)) ? single : null;
            case SpecialType.System_Decimal:
                return !double.IsNaN(number) && !double.IsInfinity(number) && Math.Abs(number) < 7.9e28 ? decimal.Parse(number.ToString("R", CultureInfo.InvariantCulture), NumberStyles.Float, CultureInfo.InvariantCulture) : null;
        }

        if (!whole || !TryRange(target, out double min, out double max) || number < min || number > max || (number == max && value is double && target is SpecialType.System_Int64 or SpecialType.System_UInt64))
        {
            return null;
        }

        return target switch
        {
            SpecialType.System_SByte => (sbyte)number,
            SpecialType.System_Byte => (byte)number,
            SpecialType.System_Int16 => (short)number,
            SpecialType.System_UInt16 => (ushort)number,
            SpecialType.System_Int32 => (int)number,
            SpecialType.System_UInt32 => (uint)number,
            SpecialType.System_Int64 => (long)number,
            _ => (ulong)number,
        };
    }

    public static object? Parse(string text, SpecialType target)
    {
        CultureInfo culture = CultureInfo.InvariantCulture;
        return target switch
        {
            SpecialType.System_SByte => sbyte.TryParse(text, NumberStyles.Integer, culture, out sbyte sb) ? sb : null,
            SpecialType.System_Byte => byte.TryParse(text, NumberStyles.Integer, culture, out byte b) ? b : null,
            SpecialType.System_Int16 => short.TryParse(text, NumberStyles.Integer, culture, out short s) ? s : null,
            SpecialType.System_UInt16 => ushort.TryParse(text, NumberStyles.Integer, culture, out ushort us) ? us : null,
            SpecialType.System_Int32 => int.TryParse(text, NumberStyles.Integer, culture, out int i) ? i : null,
            SpecialType.System_UInt32 => uint.TryParse(text, NumberStyles.Integer, culture, out uint ui) ? ui : null,
            SpecialType.System_Int64 => long.TryParse(text, NumberStyles.Integer, culture, out long l) ? l : null,
            SpecialType.System_UInt64 => ulong.TryParse(text, NumberStyles.Integer, culture, out ulong ul) ? ul : null,
            SpecialType.System_Single => float.TryParse(text, NumberStyles.Float, culture, out float f) ? f : null,
            SpecialType.System_Double => double.TryParse(text, NumberStyles.Float, culture, out double d) ? d : null,
            SpecialType.System_Decimal => decimal.TryParse(text, NumberStyles.Number, culture, out decimal m) ? m : null,
            _ => null,
        };
    }

    public static bool IsParsableTime(string text, string typeName)
    {
        CultureInfo culture = CultureInfo.InvariantCulture;
        return typeName switch
        {
            "System.DateTime" or "System.DateOnly" or "System.TimeOnly" => DateTime.TryParse(text, culture, DateTimeStyles.None, out _),
            "System.DateTimeOffset" => DateTimeOffset.TryParse(text, culture, DateTimeStyles.None, out _),
            "System.TimeSpan" => TimeSpan.TryParse(text, culture, out _),
            _ => false,
        };
    }

    private static object? Saturated(SpecialType target, double number, int saturate)
    {
        bool high = saturate > 0;
        object? limit = target switch
        {
            SpecialType.System_Single => high ? float.MaxValue : float.MinValue,
            SpecialType.System_Decimal => high ? decimal.MaxValue : decimal.MinValue,
            SpecialType.System_SByte => high ? sbyte.MaxValue : sbyte.MinValue,
            SpecialType.System_Byte => high ? byte.MaxValue : byte.MinValue,
            SpecialType.System_Int16 => high ? short.MaxValue : short.MinValue,
            SpecialType.System_UInt16 => high ? ushort.MaxValue : ushort.MinValue,
            SpecialType.System_Int32 => high ? int.MaxValue : int.MinValue,
            SpecialType.System_UInt32 => high ? uint.MaxValue : uint.MinValue,
            SpecialType.System_Int64 => high ? long.MaxValue : long.MinValue,
            SpecialType.System_UInt64 => high ? ulong.MaxValue : ulong.MinValue,
            _ => null,
        };

        if (limit is null)
        {
            return null;
        }

        double edge = System.Convert.ToDouble(limit, CultureInfo.InvariantCulture);
        return high ? (number >= edge ? limit : null) : (number <= edge ? limit : null);
    }

    private static bool TryRange(SpecialType target, out double min, out double max)
    {
        (min, max) = target switch
        {
            SpecialType.System_SByte => (sbyte.MinValue, sbyte.MaxValue),
            SpecialType.System_Byte => (byte.MinValue, byte.MaxValue),
            SpecialType.System_Int16 => (short.MinValue, short.MaxValue),
            SpecialType.System_UInt16 => (ushort.MinValue, ushort.MaxValue),
            SpecialType.System_Int32 => (int.MinValue, int.MaxValue),
            SpecialType.System_UInt32 => (uint.MinValue, uint.MaxValue),
            SpecialType.System_Int64 => (long.MinValue, long.MaxValue),
            SpecialType.System_UInt64 => (0d, ulong.MaxValue),
            _ => (double.NaN, double.NaN),
        };
        return !double.IsNaN(min);
    }
}
