using System;
using System.Runtime.CompilerServices;

namespace Iodine.Validation;

/// <summary>
/// Provides the built-in rules for numbers.
/// </summary>
public static class NumberRules
{
    private static readonly ulong[] PowersOf10U64 =
    [
        1UL,
        10UL,
        100UL,
        1_000UL,
        10_000UL,
        100_000UL,
        1_000_000UL,
        10_000_000UL,
        100_000_000UL,
        1_000_000_000UL,
        10_000_000_000UL,
        100_000_000_000UL,
        1_000_000_000_000UL,
        10_000_000_000_000UL,
        100_000_000_000_000UL,
        1_000_000_000_000_000UL,
        10_000_000_000_000_000UL,
        100_000_000_000_000_000UL,
        1_000_000_000_000_000_000UL,
        10_000_000_000_000_000_000UL,
    ];

    private static readonly UInt128[] PowersOf10U128 = BuildPowersOf10U128();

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
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [Rule(Message = "{DisplayName} must not have more than {Precision} digits in total, with at most {Scale} decimals.")]
    public static bool PrecisionScale(decimal value, int precision, int scale, bool ignoreTrailingZeros)
    {
        int actualScale = value.Scale;
        if (!ignoreTrailingZeros && actualScale > scale)
        {
            return false;
        }

        return PrecisionScaleCore(value, actualScale, precision, scale, ignoreTrailingZeros);
    }

    private static bool PrecisionScaleCore(decimal value, int actualScale, int precision, int scale, bool ignoreTrailingZeros)
    {
        Int4 bits = default;
        decimal.GetBits(value, bits);
        uint hi = (uint)bits[2];
        ulong lo64 = ((ulong)(uint)bits[1] << 32) | (uint)bits[0];

        if (hi == 0)
        {
            if (ignoreTrailingZeros)
            {
                if (lo64 == 0)
                {
                    actualScale = 0;
                }
                else
                {
                    while (actualScale > 0)
                    {
                        (ulong q, ulong r) = Math.DivRem(lo64, 10UL);
                        if (r != 0)
                        {
                            break;
                        }

                        lo64 = q;
                        actualScale--;
                    }
                }

                if (actualScale > scale)
                {
                    return false;
                }
            }

            int maxDigits = precision - scale + actualScale;
            if (maxDigits <= 0)
            {
                return maxDigits == 0 && lo64 == 0;
            }

            return maxDigits >= PowersOf10U64.Length || lo64 < PowersOf10U64[maxDigits];
        }

        return PrecisionScaleLarge(hi, lo64, actualScale, precision, scale, ignoreTrailingZeros);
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
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [Rule(Message = "{DisplayName} must not have more than {Precision} digits in total, with at most {Scale} decimals.")]
    public static bool PrecisionScale(decimal? value, int precision, int scale, bool ignoreTrailingZeros) =>
        !value.HasValue || PrecisionScale(value.GetValueOrDefault(), precision, scale, ignoreTrailingZeros);

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool PrecisionScaleLarge(uint hi, ulong lo64, int actualScale, int precision, int scale, bool ignoreTrailingZeros)
    {
        UInt128 mantissa = new(hi, lo64);

        if (ignoreTrailingZeros)
        {
            while (actualScale > 0)
            {
                (UInt128 q, UInt128 r) = UInt128.DivRem(mantissa, 10);
                if (r != 0)
                {
                    break;
                }

                mantissa = q;
                actualScale--;
            }

            if (actualScale > scale)
            {
                return false;
            }
        }

        int maxDigits = precision - scale + actualScale;
        if (maxDigits <= 0)
        {
            return maxDigits == 0 && mantissa == 0;
        }

        if (maxDigits < PowersOf10U64.Length)
        {
            return mantissa < PowersOf10U64[maxDigits];
        }

        int highIndex = maxDigits - PowersOf10U64.Length;
        return highIndex >= PowersOf10U128.Length || mantissa < PowersOf10U128[highIndex];
    }

    private static UInt128[] BuildPowersOf10U128()
    {
        var powers = new UInt128[9];
        UInt128 current = (UInt128)10_000_000_000_000_000_000UL * 10;
        for (int i = 0; i < powers.Length; i++)
        {
            powers[i] = current;
            current *= 10;
        }

        return powers;
    }

    [InlineArray(4)]
    private struct Int4
    {
        private int _element0;
    }
}
