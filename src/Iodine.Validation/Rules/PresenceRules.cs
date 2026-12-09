using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace Iodine.Validation;

/// <summary>
/// Provides the built-in rules that check whether a value is present.
/// </summary>
public static class PresenceRules
{
    /// <summary>
    /// Checks that a value isn't <see langword="null"/>.
    /// </summary>
    /// <typeparam name="TValue">The type of the value.</typeparam>
    /// <param name="value">The value to validate.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> isn't <see langword="null"/>; otherwise, <see langword="false"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [Rule(Message = "{DisplayName} must not be null.")]
    public static bool NotNull<TValue>(TValue? value) => value is not null;

    /// <summary>
    /// Checks that a value is <see langword="null"/>.
    /// </summary>
    /// <typeparam name="TValue">The type of the value.</typeparam>
    /// <param name="value">The value to validate.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> is <see langword="null"/>; otherwise, <see langword="false"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [Rule(Message = "{DisplayName} must be null.")]
    public static bool Null<TValue>(TValue? value) => value is null;

    /// <summary>
    /// Checks that a string isn't <see langword="null"/>, empty, or white space.
    /// </summary>
    /// <param name="value">The value to validate.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> contains a character other than white space; otherwise, <see langword="false"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [Rule(Message = "{DisplayName} must not be empty.")]
    public static bool NotEmpty(string? value)
    {
        if (value is null || value.Length == 0)
        {
            return false;
        }

        if ((uint)(value[0] - '!') <= ('~' - '!'))
        {
            return true;
        }

        return !string.IsNullOrWhiteSpace(value);
    }

    /// <summary>
    /// Checks that a collection isn't <see langword="null"/> or empty.
    /// </summary>
    /// <typeparam name="TElement">The type of the elements.</typeparam>
    /// <param name="value">The value to validate.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> has at least one element; otherwise, <see langword="false"/>.</returns>
    /// <remarks>
    /// Collections that expose a count are checked without enumerating them. Other sequences are enumerated up to their
    /// first element, which allocates if their enumerator is a class or a boxed structure.
    /// </remarks>
    [Rule(Message = "{DisplayName} must not be empty.")]
    public static bool NotEmpty<TElement>(IEnumerable<TElement>? value) => value is not null && CollectionCount.HasAny(value);

    /// <summary>
    /// Checks that a value isn't the default value of its type.
    /// </summary>
    /// <typeparam name="TValue">The type of the value.</typeparam>
    /// <param name="value">The value to validate.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> isn't <see langword="default"/>; otherwise, <see langword="false"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [Rule(Message = "{DisplayName} must not be empty.")]
    public static bool NotEmpty<TValue>(TValue value)
        where TValue : struct => !EqualityComparer<TValue>.Default.Equals(value, default);

    /// <summary>
    /// Checks that a nullable value is neither <see langword="null"/> nor the default value of its underlying type.
    /// </summary>
    /// <typeparam name="TValue">The underlying type of the value.</typeparam>
    /// <param name="value">The value to validate.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> has a value other than <see langword="default"/>; otherwise, <see langword="false"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [Rule(Message = "{DisplayName} must not be empty.")]
    public static bool NotEmpty<TValue>(TValue? value)
        where TValue : struct => value.HasValue && !EqualityComparer<TValue>.Default.Equals(value.GetValueOrDefault(), default);

    /// <summary>
    /// Checks that a string is <see langword="null"/>, empty, or white space.
    /// </summary>
    /// <param name="value">The value to validate.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> is <see langword="null"/>, empty, or white space; otherwise, <see langword="false"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [Rule(Message = "{DisplayName} must be empty.")]
    public static bool Empty(string? value) => !NotEmpty(value);

    /// <summary>
    /// Checks that a collection is <see langword="null"/> or empty.
    /// </summary>
    /// <typeparam name="TElement">The type of the elements.</typeparam>
    /// <param name="value">The value to validate.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> is <see langword="null"/> or has no elements; otherwise, <see langword="false"/>.</returns>
    /// <remarks>
    /// Collections that expose a count are checked without enumerating them. Other sequences are enumerated up to their
    /// first element, which allocates if their enumerator is a class or a boxed structure.
    /// </remarks>
    [Rule(Message = "{DisplayName} must be empty.")]
    public static bool Empty<TElement>(IEnumerable<TElement>? value) => value is null || !CollectionCount.HasAny(value);

    /// <summary>
    /// Checks that a value is the default value of its type.
    /// </summary>
    /// <typeparam name="TValue">The type of the value.</typeparam>
    /// <param name="value">The value to validate.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> is <see langword="default"/>; otherwise, <see langword="false"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [Rule(Message = "{DisplayName} must be empty.")]
    public static bool Empty<TValue>(TValue value)
        where TValue : struct => EqualityComparer<TValue>.Default.Equals(value, default);

    /// <summary>
    /// Checks that a nullable value is <see langword="null"/> or the default value of its underlying type.
    /// </summary>
    /// <typeparam name="TValue">The underlying type of the value.</typeparam>
    /// <param name="value">The value to validate.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> is <see langword="null"/> or <see langword="default"/>; otherwise, <see langword="false"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [Rule(Message = "{DisplayName} must be empty.")]
    public static bool Empty<TValue>(TValue? value)
        where TValue : struct => !value.HasValue || EqualityComparer<TValue>.Default.Equals(value.GetValueOrDefault(), default);
}
