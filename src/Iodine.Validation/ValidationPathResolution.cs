using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace Iodine.Validation;

/// <summary>
/// Helpers that generated <see cref="IValidationPathResolver{T}"/> implementations call. Not intended for direct use.
/// </summary>
/// <remarks>Path resolution runs only after validation failed, so these helpers favor simplicity over allocation.</remarks>
[EditorBrowsable(EditorBrowsableState.Never)]
public static class ValidationPathResolution
{
    /// <summary>
    /// Resolves a path relative to a nested value through the value's validator.
    /// </summary>
    /// <typeparam name="T">The type the nested validator validates.</typeparam>
    /// <param name="resolver">The nested validator.</param>
    /// <param name="value">The nested value.</param>
    /// <param name="path">The path relative to <paramref name="value"/>.</param>
    /// <param name="owner">The resolved owner.</param>
    /// <param name="member">The resolved member.</param>
    /// <returns><see langword="true"/> when the path was resolved.</returns>
    public static bool Resolve<T>(IValidationPathResolver<T> resolver, T value, ReadOnlySpan<char> path, [NotNullWhen(true)] out object? owner, [NotNullWhen(true)] out string? member)
    {
        ArgumentNullException.ThrowIfNull(resolver);
        return resolver.TryResolvePath(in value, path, out owner, out member);
    }

    /// <summary>
    /// Reports that a path was not resolved.
    /// </summary>
    /// <param name="owner">Set to <see langword="null"/>.</param>
    /// <param name="member">Set to <see langword="null"/>.</param>
    /// <returns><see langword="false"/>.</returns>
    public static bool Fail(out object? owner, out string? member)
    {
        owner = null;
        member = null;
        return false;
    }

    /// <summary>
    /// Reads a leading index segment, such as <c>[2]</c>.
    /// </summary>
    /// <param name="path">The path, starting at <c>[</c>.</param>
    /// <param name="index">The index.</param>
    /// <param name="rest">The rest of the path after <c>]</c>.</param>
    /// <returns><see langword="true"/> when the path starts with an index segment.</returns>
    public static bool TryReadIndex(ReadOnlySpan<char> path, out int index, out ReadOnlySpan<char> rest)
    {
        index = 0;
        rest = default;
        if (path.Length < 3 || path[0] != '[')
        {
            return false;
        }

        int close = path.IndexOf(']');
        if (close < 2 || !int.TryParse(path[1..close], NumberStyles.None, CultureInfo.InvariantCulture, out index))
        {
            return false;
        }

        rest = path[(close + 1)..];
        return true;
    }

    /// <summary>
    /// Reads a leading key segment, such as <c>["a"]</c> or <c>[5]</c>, as <see cref="ValidationPath.Key{TKey}(string, TKey)"/> writes it.
    /// </summary>
    /// <param name="path">The path, starting at <c>[</c>.</param>
    /// <param name="segment">The whole segment, brackets included.</param>
    /// <param name="rest">The rest of the path after the segment.</param>
    /// <returns><see langword="true"/> when the path starts with a key segment.</returns>
    public static bool TryReadKey(ReadOnlySpan<char> path, out ReadOnlySpan<char> segment, out ReadOnlySpan<char> rest)
    {
        segment = default;
        rest = default;
        if (path.Length < 2 || path[0] != '[')
        {
            return false;
        }

        bool quoted = false;
        for (int i = 1; i < path.Length; i++)
        {
            char c = path[i];
            if (quoted)
            {
                if (c == '\\')
                {
                    i++;
                }
                else if (c == '"')
                {
                    quoted = false;
                }
            }
            else if (c == '"')
            {
                quoted = true;
            }
            else if (c == ']')
            {
                segment = path[..(i + 1)];
                rest = path[(i + 1)..];
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Gets the element at an index.
    /// </summary>
    /// <typeparam name="T">The type of the elements.</typeparam>
    /// <param name="items">The collection.</param>
    /// <param name="index">The index.</param>
    /// <param name="element">The element.</param>
    /// <returns><see langword="true"/> when the collection has an element at <paramref name="index"/>.</returns>
    public static bool TryGetElement<T>(IEnumerable<T> items, int index, out T element)
    {
        ArgumentNullException.ThrowIfNull(items);
        element = default!;
        if (index < 0)
        {
            return false;
        }

        if (items is IList<T> list)
        {
            if (index >= list.Count)
            {
                return false;
            }

            element = list[index];
            return true;
        }

        if (items is IReadOnlyList<T> readOnlyList)
        {
            if (index >= readOnlyList.Count)
            {
                return false;
            }

            element = readOnlyList[index];
            return true;
        }

        int position = 0;
        foreach (T item in items)
        {
            if (position++ == index)
            {
                element = item;
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Gets the value of the entry whose key a key segment names.
    /// </summary>
    /// <typeparam name="TKey">The type of the keys.</typeparam>
    /// <typeparam name="TValue">The type of the values.</typeparam>
    /// <param name="entries">The dictionary.</param>
    /// <param name="segment">The key segment, brackets included, as <see cref="TryReadKey"/> reads it.</param>
    /// <param name="value">The entry's value.</param>
    /// <returns><see langword="true"/> when an entry's key formats to <paramref name="segment"/>.</returns>
    public static bool TryGetEntry<TKey, TValue>(IEnumerable<KeyValuePair<TKey, TValue>> entries, ReadOnlySpan<char> segment, out TValue value)
        where TKey : notnull
    {
        ArgumentNullException.ThrowIfNull(entries);
        foreach (KeyValuePair<TKey, TValue> entry in entries)
        {
            if (segment.SequenceEqual(ValidationPath.Key(string.Empty, entry.Key)))
            {
                value = entry.Value;
                return true;
            }
        }

        value = default!;
        return false;
    }
}
