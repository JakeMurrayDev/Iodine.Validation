using System;
using System.ComponentModel;
using System.Globalization;

namespace Iodine.Validation;

/// <summary>
/// Builds error paths such as <c>Lines[2].Sku</c>. Generated validators call these on the failure path only.
/// </summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public static class ValidationPath
{
    /// <summary>
    /// Joins a parent path and a child path.
    /// </summary>
    /// <param name="parent">The parent path, such as <c>Address</c>.</param>
    /// <param name="child">The child path, such as <c>City</c>, <c>[2]</c>, or an empty string for the parent itself.</param>
    /// <returns>The joined path, such as <c>Address.City</c>.</returns>
    public static string Combine(string parent, string child)
    {
        if (parent.Length == 0)
        {
            return child;
        }

        if (child.Length == 0)
        {
            return parent;
        }

        return child[0] == '[' ? string.Concat(parent, child) : string.Concat(parent, ".", child);
    }

    /// <summary>
    /// Builds the path of a collection element.
    /// </summary>
    /// <param name="collection">The path of the collection, such as <c>Lines</c>.</param>
    /// <param name="index">The index of the element.</param>
    /// <returns>The element path, such as <c>Lines[2]</c>.</returns>
    public static string Index(string collection, int index) => Index(collection, index, string.Empty);

    /// <summary>
    /// Builds the path of a dictionary entry.
    /// </summary>
    /// <typeparam name="TKey">The type of the key.</typeparam>
    /// <param name="dictionary">The path of the dictionary, such as <c>Settings</c>.</param>
    /// <param name="key">The key of the entry.</param>
    /// <returns>The entry path: <c>Settings["key"]</c> for a string key, with <c>"</c> and <c>\</c> escaped; otherwise <c>Settings[5]</c>.</returns>
    public static string Key<TKey>(string dictionary, TKey key)
        where TKey : notnull
    {
        string text = key switch
        {
            string s => Quote(s),
            IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
            _ => key.ToString() ?? string.Empty,
        };

        return string.Concat(dictionary, "[", text, "]");
    }

    private static string Quote(string key)
    {
        if (key.AsSpan().IndexOfAny('"', '\\') < 0)
        {
            return string.Concat("\"", key, "\"");
        }

        var builder = new System.Text.StringBuilder(key.Length + 4);
        builder.Append('"');
        foreach (char c in key)
        {
            if (c is '"' or '\\')
            {
                builder.Append('\\');
            }

            builder.Append(c);
        }

        return builder.Append('"').ToString();
    }

    internal static string Index(string collection, int index, string child)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);

        int digits = 1;
        for (int remaining = index; remaining >= 10; remaining /= 10)
        {
            digits++;
        }

        bool dot = child.Length != 0 && child[0] != '[';
        int length = collection.Length + digits + 2 + (dot ? 1 : 0) + child.Length;

        return string.Create(length, (collection, index, child, dot), static (span, state) =>
        {
            state.collection.AsSpan().CopyTo(span);
            int position = state.collection.Length;
            span[position++] = '[';
            state.index.TryFormat(span[position..], out int written, default, CultureInfo.InvariantCulture);
            position += written;
            span[position++] = ']';
            if (state.dot)
            {
                span[position++] = '.';
            }

            state.child.AsSpan().CopyTo(span[position..]);
        });
    }
}
