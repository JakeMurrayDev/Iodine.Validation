using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;

namespace Iodine.Validation.Generator;

/// <summary>
/// Represents an immutable array that compares by content, so incremental pipeline models can be cached.
/// </summary>
/// <typeparam name="T">The type of the elements.</typeparam>
internal readonly struct EquatableArray<T> : IEquatable<EquatableArray<T>>
    where T : IEquatable<T>
{
    private readonly ImmutableArray<T> _items;

    /// <summary>
    /// Initializes a new instance of the <see cref="EquatableArray{T}"/> structure.
    /// </summary>
    /// <param name="items">The elements.</param>
    public EquatableArray(ImmutableArray<T> items) => _items = items;

    /// <summary>
    /// Gets the number of elements.
    /// </summary>
    public int Length => _items.IsDefault ? 0 : _items.Length;

    /// <summary>
    /// Returns the elements as an <see cref="ImmutableArray{T}"/>.
    /// </summary>
    /// <returns>The elements, or an empty array for a default instance.</returns>
    public ImmutableArray<T> AsImmutableArray() => _items.IsDefault ? ImmutableArray<T>.Empty : _items;

    /// <inheritdoc/>
    public bool Equals(EquatableArray<T> other) => AsImmutableArray().SequenceEqual(other.AsImmutableArray());

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is EquatableArray<T> other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        int hash = 17;
        foreach (T item in AsImmutableArray())
        {
            hash = unchecked((hash * 31) + EqualityComparer<T>.Default.GetHashCode(item));
        }

        return hash;
    }
}
