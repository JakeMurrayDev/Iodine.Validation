using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace Iodine.Validation;

/// <summary>
/// Helpers that generated <see cref="IValidationPathResolver{T}"/> implementations call. Not intended for direct use.
/// </summary>
/// <remarks>
/// Path resolution runs only after validation failed, but a form resolves every issue on every change, so lookups in
/// lists, arrays and string-keyed dictionaries don't allocate.
/// </remarks>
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
    /// <remarks>
    /// A <see cref="Dictionary{TKey, TValue}"/> with string keys is searched by key, through its span lookup. Other entries
    /// are compared one by one with the segment, in place: string keys don't allocate, and other keys are formatted on the stack.
    /// </remarks>
    public static bool TryGetEntry<TKey, TValue>(IEnumerable<KeyValuePair<TKey, TValue>> entries, ReadOnlySpan<char> segment, out TValue value)
        where TKey : notnull
    {
        ArgumentNullException.ThrowIfNull(entries);
        value = default!;
        if (segment.Length < 2 || segment[0] != '[' || segment[^1] != ']')
        {
            return false;
        }

        ReadOnlySpan<char> text = segment[1..^1];
        if (typeof(TKey) == typeof(string)
            && entries is Dictionary<string, TValue> byString
            && byString.TryGetAlternateLookup(out Dictionary<string, TValue>.AlternateLookup<ReadOnlySpan<char>> lookup))
        {
            return TryGetByString(lookup, text, out value);
        }

        if (entries is Dictionary<TKey, TValue> dictionary)
        {
            foreach (KeyValuePair<TKey, TValue> entry in dictionary)
            {
                if (KeyEquals(text, entry.Key))
                {
                    value = entry.Value;
                    return true;
                }
            }

            return false;
        }

        foreach (KeyValuePair<TKey, TValue> entry in entries)
        {
            if (KeyEquals(text, entry.Key))
            {
                value = entry.Value;
                return true;
            }
        }

        return false;
    }

    private static bool TryGetByString<TValue>(Dictionary<string, TValue>.AlternateLookup<ReadOnlySpan<char>> lookup, ReadOnlySpan<char> text, out TValue value)
    {
        value = default!;
        if (text.Length < 2 || text[0] != '"' || text[^1] != '"')
        {
            return false;
        }

        ReadOnlySpan<char> quoted = text[1..^1];
        if (quoted.IndexOfAny('"', '\\') < 0)
        {
            return lookup.TryGetValue(quoted, out value!);
        }

        Span<char> key = quoted.Length <= 256 ? stackalloc char[256] : new char[quoted.Length];
        int length = 0;
        for (int i = 0; i < quoted.Length; i++)
        {
            char c = quoted[i];
            if (c == '"')
            {
                return false;
            }

            if (c == '\\')
            {
                if (++i == quoted.Length || quoted[i] is not ('"' or '\\'))
                {
                    return false;
                }

                c = quoted[i];
            }

            key[length++] = c;
        }

        return lookup.TryGetValue(key[..length], out value!);
    }

    /// <summary>
    /// Compares the text inside a key segment's brackets with a key as <see cref="ValidationPath.Key{TKey}(string, TKey)"/>
    /// writes it, without building a path string.
    /// </summary>
    /// <remarks>
    /// Keys are formatted as <see cref="ValidationPath.Key{TKey}(string, TKey)"/> formats them: <see cref="ISpanFormattable"/>
    /// first, in the invariant culture. The interpolated string handler does that without boxing value types once the JIT
    /// has optimized it, which a cast to <see cref="ISpanFormattable"/> would not.
    /// </remarks>
    private static bool KeyEquals<TKey>(ReadOnlySpan<char> text, TKey key)
        where TKey : notnull
    {
        if (key is string s)
        {
            return QuotedEquals(text, s);
        }

        Span<char> formatted = stackalloc char[64];
        var handler = new MemoryExtensions.TryWriteInterpolatedStringHandler(0, 1, formatted, CultureInfo.InvariantCulture, out _);
        handler.AppendFormatted(key);
        if (formatted.TryWrite(CultureInfo.InvariantCulture, ref handler, out int written))
        {
            return text.SequenceEqual(formatted[..written]);
        }

        string fallback = key switch
        {
            IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
            _ => key.ToString() ?? string.Empty,
        };

        return text.SequenceEqual(fallback);
    }

    private static bool QuotedEquals(ReadOnlySpan<char> text, string key)
    {
        if (text.Length < 2 || text[0] != '"' || text[^1] != '"')
        {
            return false;
        }

        ReadOnlySpan<char> quoted = text[1..^1];
        if (key.AsSpan().IndexOfAny('"', '\\') < 0)
        {
            return quoted.SequenceEqual(key);
        }

        int position = 0;
        foreach (char c in key)
        {
            if (c is '"' or '\\')
            {
                if (position == quoted.Length || quoted[position++] != '\\')
                {
                    return false;
                }
            }

            if (position == quoted.Length || quoted[position++] != c)
            {
                return false;
            }
        }

        return position == quoted.Length;
    }
}
