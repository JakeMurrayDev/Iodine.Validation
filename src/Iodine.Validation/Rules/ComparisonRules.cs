using System;
using System.Collections.Generic;

namespace Iodine.Validation;

/// <summary>
/// Provides the built-in rules that compare a value with another value.
/// </summary>
/// <remarks>
/// Ordering rules compare with <see cref="IComparable{T}.CompareTo(T)"/> through a constrained call, so they don't box,
/// and compare strings ordinally. A <see langword="null"/> value, or a <see langword="null"/> value to compare with,
/// passes; combine them with <see cref="PresenceRules.NotNull{TValue}(TValue)"/> to require a value.
/// </remarks>
public static class ComparisonRules
{
    /// <summary>
    /// Checks that a value equals another value, using the default equality comparer (ordinal for strings).
    /// </summary>
    /// <typeparam name="TValue">The type of the values.</typeparam>
    /// <param name="value">The value to validate.</param>
    /// <param name="comparisonValue">The value to compare with.</param>
    /// <returns><see langword="true"/> if the values are equal; otherwise, <see langword="false"/>.</returns>
    [Rule(Message = "{DisplayName} must be equal to {ComparisonValue}.")]
    public static bool Equal<TValue>(TValue value, TValue comparisonValue) =>
        EqualityComparer<TValue>.Default.Equals(value, comparisonValue);

    /// <summary>
    /// Checks that a value doesn't equal another value, using the default equality comparer (ordinal for strings).
    /// </summary>
    /// <typeparam name="TValue">The type of the values.</typeparam>
    /// <param name="value">The value to validate.</param>
    /// <param name="comparisonValue">The value to compare with.</param>
    /// <returns><see langword="true"/> if the values aren't equal; otherwise, <see langword="false"/>.</returns>
    [Rule(Message = "{DisplayName} must not be equal to {ComparisonValue}.")]
    public static bool NotEqual<TValue>(TValue value, TValue comparisonValue) =>
        !EqualityComparer<TValue>.Default.Equals(value, comparisonValue);

    /// <summary>
    /// Checks that a value is less than another value.
    /// </summary>
    /// <typeparam name="TValue">The type of the values.</typeparam>
    /// <param name="value">The value to validate.</param>
    /// <param name="comparisonValue">The value to compare with.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> is less than <paramref name="comparisonValue"/>; otherwise, <see langword="false"/>.</returns>
    [Rule(Message = "{DisplayName} must be less than {ComparisonValue}.")]
    public static bool LessThan<TValue>(TValue value, TValue comparisonValue)
        where TValue : IComparable<TValue>? =>
        value is null || comparisonValue is null || Compare(value, comparisonValue) < 0;

    /// <summary>
    /// Checks that a nullable value is less than another value. A <see langword="null"/> value passes.
    /// </summary>
    /// <typeparam name="TValue">The underlying type of the values.</typeparam>
    /// <param name="value">The value to validate.</param>
    /// <param name="comparisonValue">The value to compare with.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> is <see langword="null"/> or less than <paramref name="comparisonValue"/>; otherwise, <see langword="false"/>.</returns>
    [Rule(Message = "{DisplayName} must be less than {ComparisonValue}.")]
    public static bool LessThan<TValue>(TValue? value, TValue comparisonValue)
        where TValue : struct, IComparable<TValue> =>
        !value.HasValue || Compare(value.GetValueOrDefault(), comparisonValue) < 0;

    /// <summary>
    /// Checks that a nullable value is less than another nullable value. Passes when either is <see langword="null"/>.
    /// </summary>
    /// <typeparam name="TValue">The underlying type of the values.</typeparam>
    /// <param name="value">The value to validate.</param>
    /// <param name="comparisonValue">The value to compare with.</param>
    /// <returns><see langword="true"/> if either value is <see langword="null"/> or <paramref name="value"/> is less than <paramref name="comparisonValue"/>; otherwise, <see langword="false"/>.</returns>
    [Rule(Message = "{DisplayName} must be less than {ComparisonValue}.")]
    public static bool LessThan<TValue>(TValue? value, TValue? comparisonValue)
        where TValue : struct, IComparable<TValue> =>
        !value.HasValue || !comparisonValue.HasValue || Compare(value.GetValueOrDefault(), comparisonValue.GetValueOrDefault()) < 0;

    /// <summary>
    /// Checks that a value is less than or equal to another value.
    /// </summary>
    /// <typeparam name="TValue">The type of the values.</typeparam>
    /// <param name="value">The value to validate.</param>
    /// <param name="comparisonValue">The value to compare with.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> is less than or equal to <paramref name="comparisonValue"/>; otherwise, <see langword="false"/>.</returns>
    [Rule(Message = "{DisplayName} must be less than or equal to {ComparisonValue}.")]
    public static bool LessThanOrEqual<TValue>(TValue value, TValue comparisonValue)
        where TValue : IComparable<TValue>? =>
        value is null || comparisonValue is null || Compare(value, comparisonValue) <= 0;

    /// <summary>
    /// Checks that a nullable value is less than or equal to another value. A <see langword="null"/> value passes.
    /// </summary>
    /// <typeparam name="TValue">The underlying type of the values.</typeparam>
    /// <param name="value">The value to validate.</param>
    /// <param name="comparisonValue">The value to compare with.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> is <see langword="null"/> or less than or equal to <paramref name="comparisonValue"/>; otherwise, <see langword="false"/>.</returns>
    [Rule(Message = "{DisplayName} must be less than or equal to {ComparisonValue}.")]
    public static bool LessThanOrEqual<TValue>(TValue? value, TValue comparisonValue)
        where TValue : struct, IComparable<TValue> =>
        !value.HasValue || Compare(value.GetValueOrDefault(), comparisonValue) <= 0;

    /// <summary>
    /// Checks that a nullable value is less than or equal to another nullable value. Passes when either is <see langword="null"/>.
    /// </summary>
    /// <typeparam name="TValue">The underlying type of the values.</typeparam>
    /// <param name="value">The value to validate.</param>
    /// <param name="comparisonValue">The value to compare with.</param>
    /// <returns><see langword="true"/> if either value is <see langword="null"/> or <paramref name="value"/> is less than or equal to <paramref name="comparisonValue"/>; otherwise, <see langword="false"/>.</returns>
    [Rule(Message = "{DisplayName} must be less than or equal to {ComparisonValue}.")]
    public static bool LessThanOrEqual<TValue>(TValue? value, TValue? comparisonValue)
        where TValue : struct, IComparable<TValue> =>
        !value.HasValue || !comparisonValue.HasValue || Compare(value.GetValueOrDefault(), comparisonValue.GetValueOrDefault()) <= 0;

    /// <summary>
    /// Checks that a value is greater than another value.
    /// </summary>
    /// <typeparam name="TValue">The type of the values.</typeparam>
    /// <param name="value">The value to validate.</param>
    /// <param name="comparisonValue">The value to compare with.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> is greater than <paramref name="comparisonValue"/>; otherwise, <see langword="false"/>.</returns>
    [Rule(Message = "{DisplayName} must be greater than {ComparisonValue}.")]
    public static bool GreaterThan<TValue>(TValue value, TValue comparisonValue)
        where TValue : IComparable<TValue>? =>
        value is null || comparisonValue is null || Compare(value, comparisonValue) > 0;

    /// <summary>
    /// Checks that a nullable value is greater than another value. A <see langword="null"/> value passes.
    /// </summary>
    /// <typeparam name="TValue">The underlying type of the values.</typeparam>
    /// <param name="value">The value to validate.</param>
    /// <param name="comparisonValue">The value to compare with.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> is <see langword="null"/> or greater than <paramref name="comparisonValue"/>; otherwise, <see langword="false"/>.</returns>
    [Rule(Message = "{DisplayName} must be greater than {ComparisonValue}.")]
    public static bool GreaterThan<TValue>(TValue? value, TValue comparisonValue)
        where TValue : struct, IComparable<TValue> =>
        !value.HasValue || Compare(value.GetValueOrDefault(), comparisonValue) > 0;

    /// <summary>
    /// Checks that a nullable value is greater than another nullable value. Passes when either is <see langword="null"/>.
    /// </summary>
    /// <typeparam name="TValue">The underlying type of the values.</typeparam>
    /// <param name="value">The value to validate.</param>
    /// <param name="comparisonValue">The value to compare with.</param>
    /// <returns><see langword="true"/> if either value is <see langword="null"/> or <paramref name="value"/> is greater than <paramref name="comparisonValue"/>; otherwise, <see langword="false"/>.</returns>
    [Rule(Message = "{DisplayName} must be greater than {ComparisonValue}.")]
    public static bool GreaterThan<TValue>(TValue? value, TValue? comparisonValue)
        where TValue : struct, IComparable<TValue> =>
        !value.HasValue || !comparisonValue.HasValue || Compare(value.GetValueOrDefault(), comparisonValue.GetValueOrDefault()) > 0;

    /// <summary>
    /// Checks that a value is greater than or equal to another value.
    /// </summary>
    /// <typeparam name="TValue">The type of the values.</typeparam>
    /// <param name="value">The value to validate.</param>
    /// <param name="comparisonValue">The value to compare with.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> is greater than or equal to <paramref name="comparisonValue"/>; otherwise, <see langword="false"/>.</returns>
    [Rule(Message = "{DisplayName} must be greater than or equal to {ComparisonValue}.")]
    public static bool GreaterThanOrEqual<TValue>(TValue value, TValue comparisonValue)
        where TValue : IComparable<TValue>? =>
        value is null || comparisonValue is null || Compare(value, comparisonValue) >= 0;

    /// <summary>
    /// Checks that a nullable value is greater than or equal to another value. A <see langword="null"/> value passes.
    /// </summary>
    /// <typeparam name="TValue">The underlying type of the values.</typeparam>
    /// <param name="value">The value to validate.</param>
    /// <param name="comparisonValue">The value to compare with.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> is <see langword="null"/> or greater than or equal to <paramref name="comparisonValue"/>; otherwise, <see langword="false"/>.</returns>
    [Rule(Message = "{DisplayName} must be greater than or equal to {ComparisonValue}.")]
    public static bool GreaterThanOrEqual<TValue>(TValue? value, TValue comparisonValue)
        where TValue : struct, IComparable<TValue> =>
        !value.HasValue || Compare(value.GetValueOrDefault(), comparisonValue) >= 0;

    /// <summary>
    /// Checks that a nullable value is greater than or equal to another nullable value. Passes when either is <see langword="null"/>.
    /// </summary>
    /// <typeparam name="TValue">The underlying type of the values.</typeparam>
    /// <param name="value">The value to validate.</param>
    /// <param name="comparisonValue">The value to compare with.</param>
    /// <returns><see langword="true"/> if either value is <see langword="null"/> or <paramref name="value"/> is greater than or equal to <paramref name="comparisonValue"/>; otherwise, <see langword="false"/>.</returns>
    [Rule(Message = "{DisplayName} must be greater than or equal to {ComparisonValue}.")]
    public static bool GreaterThanOrEqual<TValue>(TValue? value, TValue? comparisonValue)
        where TValue : struct, IComparable<TValue> =>
        !value.HasValue || !comparisonValue.HasValue || Compare(value.GetValueOrDefault(), comparisonValue.GetValueOrDefault()) >= 0;

    /// <summary>
    /// Checks that a value lies between two values, including both bounds.
    /// </summary>
    /// <typeparam name="TValue">The type of the values.</typeparam>
    /// <param name="value">The value to validate.</param>
    /// <param name="from">The lowest allowed value.</param>
    /// <param name="to">The highest allowed value.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> is at least <paramref name="from"/> and at most <paramref name="to"/>; otherwise, <see langword="false"/>.</returns>
    [Rule(Message = "{DisplayName} must be between {From} and {To}.")]
    public static bool InclusiveBetween<TValue>(TValue value, TValue from, TValue to)
        where TValue : IComparable<TValue>? =>
        value is null || from is null || to is null || (Compare(value, from) >= 0 && Compare(value, to) <= 0);

    /// <summary>
    /// Checks that a nullable value lies between two values, including both bounds. A <see langword="null"/> value passes.
    /// </summary>
    /// <typeparam name="TValue">The underlying type of the values.</typeparam>
    /// <param name="value">The value to validate.</param>
    /// <param name="from">The lowest allowed value.</param>
    /// <param name="to">The highest allowed value.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> is <see langword="null"/> or lies between <paramref name="from"/> and <paramref name="to"/>; otherwise, <see langword="false"/>.</returns>
    [Rule(Message = "{DisplayName} must be between {From} and {To}.")]
    public static bool InclusiveBetween<TValue>(TValue? value, TValue from, TValue to)
        where TValue : struct, IComparable<TValue> =>
        !value.HasValue || (Compare(value.GetValueOrDefault(), from) >= 0 && Compare(value.GetValueOrDefault(), to) <= 0);

    /// <summary>
    /// Checks that a value lies between two values, excluding both bounds.
    /// </summary>
    /// <typeparam name="TValue">The type of the values.</typeparam>
    /// <param name="value">The value to validate.</param>
    /// <param name="from">The value that <paramref name="value"/> must be greater than.</param>
    /// <param name="to">The value that <paramref name="value"/> must be less than.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> is greater than <paramref name="from"/> and less than <paramref name="to"/>; otherwise, <see langword="false"/>.</returns>
    [Rule(Message = "{DisplayName} must be between {From} and {To} (exclusive).")]
    public static bool ExclusiveBetween<TValue>(TValue value, TValue from, TValue to)
        where TValue : IComparable<TValue>? =>
        value is null || from is null || to is null || (Compare(value, from) > 0 && Compare(value, to) < 0);

    /// <summary>
    /// Checks that a nullable value lies between two values, excluding both bounds. A <see langword="null"/> value passes.
    /// </summary>
    /// <typeparam name="TValue">The underlying type of the values.</typeparam>
    /// <param name="value">The value to validate.</param>
    /// <param name="from">The value that <paramref name="value"/> must be greater than.</param>
    /// <param name="to">The value that <paramref name="value"/> must be less than.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> is <see langword="null"/> or lies strictly between <paramref name="from"/> and <paramref name="to"/>; otherwise, <see langword="false"/>.</returns>
    [Rule(Message = "{DisplayName} must be between {From} and {To} (exclusive).")]
    public static bool ExclusiveBetween<TValue>(TValue? value, TValue from, TValue to)
        where TValue : struct, IComparable<TValue> =>
        !value.HasValue || (Compare(value.GetValueOrDefault(), from) > 0 && Compare(value.GetValueOrDefault(), to) < 0);

    private static int Compare<TValue>(TValue value, TValue comparisonValue)
        where TValue : IComparable<TValue>?
    {
        if (typeof(TValue) == typeof(string))
        {
            return string.CompareOrdinal((string)(object)value!, (string)(object)comparisonValue!);
        }

        return value!.CompareTo(comparisonValue);
    }
}
