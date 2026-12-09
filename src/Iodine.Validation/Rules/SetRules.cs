using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace Iodine.Validation;

/// <summary>
/// Provides the built-in rules that check a value against a set of values.
/// </summary>
/// <remarks>
/// A <see langword="null"/> value passes; combine these rules with <see cref="PresenceRules.NotNull{TValue}(TValue)"/>
/// to require a value. The source generator turns the constant values at a call site into a static array, so a call
/// allocates nothing.
/// </remarks>
public static class SetRules
{
    /// <summary>
    /// Checks that a value equals one of the allowed values, using the default equality comparer (ordinal for strings).
    /// </summary>
    /// <typeparam name="TValue">The type of the values.</typeparam>
    /// <param name="value">The value to validate.</param>
    /// <param name="values">The allowed values.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> is <see langword="null"/> or equals one of <paramref name="values"/>; otherwise, <see langword="false"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [Rule(Message = "{DisplayName} must be one of the allowed values.")]
    public static bool In<TValue>(TValue value, params TValue[] values)
    {
        ArgumentNullException.ThrowIfNull(values);
        return value is null || Contains(value, values);
    }

    /// <summary>
    /// Checks that a value doesn't equal any of the disallowed values, using the default equality comparer (ordinal for strings).
    /// </summary>
    /// <typeparam name="TValue">The type of the values.</typeparam>
    /// <param name="value">The value to validate.</param>
    /// <param name="values">The disallowed values.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> is <see langword="null"/> or equals none of <paramref name="values"/>; otherwise, <see langword="false"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [Rule(Message = "{DisplayName} must not be one of the disallowed values.")]
    public static bool NotIn<TValue>(TValue value, params TValue[] values)
    {
        ArgumentNullException.ThrowIfNull(values);
        return value is null || !Contains(value, values);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool Contains<TValue>(TValue value, TValue[] values)
    {
        if (typeof(TValue) == typeof(string))
        {
            string target = (string)(object)value!;
            string[] candidates = (string[])(object)values;
            for (int i = 0; i < candidates.Length; i++)
            {
                if (string.Equals(target, candidates[i], StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        EqualityComparer<TValue> comparer = EqualityComparer<TValue>.Default;
        for (int i = 0; i < values.Length; i++)
        {
            if (comparer.Equals(value, values[i]))
            {
                return true;
            }
        }

        return false;
    }
}
