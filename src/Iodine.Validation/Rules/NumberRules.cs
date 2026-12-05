using System;

namespace Iodine.Validation;

/// <summary>
/// Provides the built-in rules for numbers.
/// </summary>
public static class NumberRules
{
    /// <summary>
    /// Checks that a number has at most <paramref name="precision"/> significant digits, of which at most
    /// <paramref name="scale"/> follow the decimal point.
    /// </summary>
    /// <param name="value">The value to validate.</param>
    /// <param name="precision">The maximum number of significant digits.</param>
    /// <param name="scale">The maximum number of digits after the decimal point.</param>
    /// <param name="ignoreTrailingZeros"><see langword="true"/> to ignore zeros at the end of the fractional part, such as in <c>1.50</c>; otherwise, <see langword="false"/>.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> fits the precision and scale; otherwise, <see langword="false"/>.</returns>
    /// <remarks>
    /// This matches FluentValidation's <c>PrecisionScale</c> and SQL <c>decimal(precision, scale)</c>: at most
    /// <paramref name="precision"/> minus <paramref name="scale"/> digits may precede the decimal point. The scale of a
    /// <see cref="decimal"/> includes trailing zeros (<c>1.50m</c> has two decimals) unless <paramref name="ignoreTrailingZeros"/> is set.
    /// </remarks>
    [Rule(Message = "{DisplayName} must not have more than {Precision} digits in total, with at most {Scale} decimals.")]
    public static bool PrecisionScale(decimal value, int precision, int scale, bool ignoreTrailingZeros)
    {
        Span<int> bits = stackalloc int[4];
        decimal.GetBits(value, bits);
        UInt128 mantissa = new((ulong)(uint)bits[2], ((ulong)(uint)bits[1] << 32) | (uint)bits[0]);
        int actualScale = value.Scale;

        if (ignoreTrailingZeros)
        {
            while (actualScale > 0 && mantissa % 10 == 0)
            {
                mantissa /= 10;
                actualScale--;
            }
        }

        int digits = 0;
        while (mantissa != 0)
        {
            mantissa /= 10;
            digits++;
        }

        int integerDigits = digits - actualScale;
        return actualScale <= scale && integerDigits <= precision - scale;
    }

    /// <summary>
    /// Checks that a nullable number has at most <paramref name="precision"/> significant digits, of which at most
    /// <paramref name="scale"/> follow the decimal point. A <see langword="null"/> value passes.
    /// </summary>
    /// <param name="value">The value to validate.</param>
    /// <param name="precision">The maximum number of significant digits.</param>
    /// <param name="scale">The maximum number of digits after the decimal point.</param>
    /// <param name="ignoreTrailingZeros"><see langword="true"/> to ignore zeros at the end of the fractional part, such as in <c>1.50</c>; otherwise, <see langword="false"/>.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> is <see langword="null"/> or fits the precision and scale; otherwise, <see langword="false"/>.</returns>
    [Rule(Message = "{DisplayName} must not have more than {Precision} digits in total, with at most {Scale} decimals.")]
    public static bool PrecisionScale(decimal? value, int precision, int scale, bool ignoreTrailingZeros) =>
        !value.HasValue || PrecisionScale(value.GetValueOrDefault(), precision, scale, ignoreTrailingZeros);
}
