using System;
using System.Buffers;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Iodine.Validation;

/// <summary>
/// Provides the built-in rules for collections.
/// </summary>
/// <remarks>
/// A <see langword="null"/> collection passes every rule in this class; combine them with
/// <see cref="PresenceRules.NotNull{TValue}(TValue)"/> to require a collection. Collections that expose a count are
/// counted without being enumerated. Other sequences are enumerated, which allocates if their enumerator is a class
/// or a boxed structure.
/// </remarks>
public static class CollectionRules
{
    private const int SmallCollectionLimit = 32;

    /// <summary>
    /// Checks that a collection has at least a number of elements.
    /// </summary>
    /// <typeparam name="TElement">The type of the elements.</typeparam>
    /// <param name="value">The value to validate.</param>
    /// <param name="min">The minimum number of elements.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> is <see langword="null"/> or has at least <paramref name="min"/> elements; otherwise, <see langword="false"/>.</returns>
    [Rule(Message = "{DisplayName} must contain at least {Min} items.")]
    public static bool MinCount<TElement>(IEnumerable<TElement>? value, int min) =>
        value is null || CollectionCount.CountUpTo(value, min) >= min;

    /// <summary>
    /// Checks that a collection has at most a number of elements.
    /// </summary>
    /// <typeparam name="TElement">The type of the elements.</typeparam>
    /// <param name="value">The value to validate.</param>
    /// <param name="max">The maximum number of elements.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> is <see langword="null"/> or has at most <paramref name="max"/> elements; otherwise, <see langword="false"/>.</returns>
    [Rule(Message = "{DisplayName} must contain at most {Max} items.")]
    public static bool MaxCount<TElement>(IEnumerable<TElement>? value, int max) =>
        value is null || CollectionCount.CountUpTo(value, SaturatingIncrement(max)) <= max;

    /// <summary>
    /// Checks that the number of elements in a collection lies between two values, including both bounds.
    /// </summary>
    /// <typeparam name="TElement">The type of the elements.</typeparam>
    /// <param name="value">The value to validate.</param>
    /// <param name="min">The minimum number of elements.</param>
    /// <param name="max">The maximum number of elements.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> is <see langword="null"/> or has between <paramref name="min"/> and <paramref name="max"/> elements; otherwise, <see langword="false"/>.</returns>
    [Rule(Message = "{DisplayName} must contain between {Min} and {Max} items.")]
    public static bool Count<TElement>(IEnumerable<TElement>? value, int min, int max)
    {
        if (value is null)
        {
            return true;
        }

        int count = CollectionCount.CountUpTo(value, SaturatingIncrement(max));
        return count >= min && count <= max;
    }

    /// <summary>
    /// Checks that a collection doesn't contain two equal elements, using the default equality comparer.
    /// </summary>
    /// <typeparam name="TElement">The type of the elements.</typeparam>
    /// <param name="value">The value to validate.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> is <see langword="null"/> or its elements are distinct; otherwise, <see langword="false"/>.</returns>
    /// <remarks>
    /// Collections of up to 32 elements are compared pairwise without allocating; sequences that aren't arrays or lists
    /// are buffered in an array rented from <see cref="ArrayPool{T}.Shared"/>. Larger collections are checked with a
    /// <see cref="HashSet{T}"/>, which allocates. A <see cref="HashSet{T}"/> that uses the default comparer passes without
    /// being enumerated. Enumerating a sequence that isn't an array or a list allocates if its enumerator is a class or a
    /// boxed structure.
    /// </remarks>
    [Rule(Message = "{DisplayName} must not contain duplicate items.")]
    public static bool Unique<TElement>(IEnumerable<TElement>? value)
    {
        switch (value)
        {
            case null:
                return true;
            case TElement[] array:
                return IsUnique(new ReadOnlySpan<TElement>(array));
            case List<TElement> list:
                return IsUnique(CollectionsMarshal.AsSpan(list));
            case HashSet<TElement> set when ReferenceEquals(set.Comparer, EqualityComparer<TElement>.Default):
                return true;
            case IReadOnlyList<TElement> readOnlyList when readOnlyList.Count <= SmallCollectionLimit:
                return IsUniqueSmall<IReadOnlyList<TElement>, TElement>(readOnlyList);
            case IList<TElement> indexed when indexed.Count <= SmallCollectionLimit:
                return IsUniqueSmall<ReadOnlyListAdapter<TElement>, TElement>(new ReadOnlyListAdapter<TElement>(indexed));
            default:
                return IsUniqueSequence(value);
        }
    }

    /// <summary>
    /// Checks that no two elements of a collection have equal keys, using the default equality comparer for the keys.
    /// </summary>
    /// <typeparam name="TElement">The type of the elements.</typeparam>
    /// <typeparam name="TKey">The type of the keys.</typeparam>
    /// <param name="value">The value to validate.</param>
    /// <param name="keySelector">A function that returns the key of an element.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> is <see langword="null"/> or the keys of its elements are distinct; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="keySelector"/> is <see langword="null"/>.</exception>
    /// <remarks>
    /// The source generator passes a capture-free lambda such as <c>x =&gt; x.Sku</c> as a static lambda, which the compiler
    /// caches, so a call allocates no delegate. The keys of collections of up to 32 elements are buffered in an array rented
    /// from <see cref="ArrayPool{T}.Shared"/> and compared pairwise without allocating; collections that expose an indexer are
    /// read without being enumerated. Larger collections are checked with a
    /// <see cref="HashSet{T}"/>, which allocates. Every element, including a <see langword="null"/> element, is passed to
    /// <paramref name="keySelector"/>. Enumerating a sequence that isn't an array or a list allocates if its enumerator is a
    /// class or a boxed structure.
    /// </remarks>
    [Rule(Message = "{DisplayName} must not contain items with duplicate keys.")]
    public static bool Unique<TElement, TKey>(IEnumerable<TElement>? value, Func<TElement, TKey> keySelector)
    {
        ArgumentNullException.ThrowIfNull(keySelector);
        switch (value)
        {
            case null:
                return true;
            case TElement[] array:
                return AreKeysUnique(new ReadOnlySpan<TElement>(array), keySelector);
            case List<TElement> list:
                return AreKeysUnique(CollectionsMarshal.AsSpan(list), keySelector);
            case IReadOnlyList<TElement> readOnlyList when readOnlyList.Count <= SmallCollectionLimit:
                return AreKeysUniqueSmall(readOnlyList, keySelector);
            case IList<TElement> indexed when indexed.Count <= SmallCollectionLimit:
                return AreKeysUniqueSmall(new ReadOnlyListAdapter<TElement>(indexed), keySelector);
            default:
                return AreKeysUniqueSequence(value, keySelector);
        }
    }

    private static int SaturatingIncrement(int value) => value == int.MaxValue ? value : value + 1;

    private static bool IsUnique<TElement>(ReadOnlySpan<TElement> elements)
    {
        if (elements.Length > SmallCollectionLimit)
        {
            return IsUniqueLarge(elements, null);
        }

        EqualityComparer<TElement> comparer = EqualityComparer<TElement>.Default;
        for (int i = 1; i < elements.Length; i++)
        {
            for (int j = 0; j < i; j++)
            {
                if (comparer.Equals(elements[i], elements[j]))
                {
                    return false;
                }
            }
        }

        return true;
    }

    private static bool IsUniqueSmall<TList, TElement>(TList elements)
        where TList : IReadOnlyList<TElement>
    {
        EqualityComparer<TElement> comparer = EqualityComparer<TElement>.Default;
        int count = elements.Count;
        for (int i = 1; i < count; i++)
        {
            TElement current = elements[i];
            for (int j = 0; j < i; j++)
            {
                if (comparer.Equals(current, elements[j]))
                {
                    return false;
                }
            }
        }

        return true;
    }

    private static bool IsUniqueSequence<TElement>(IEnumerable<TElement> value)
    {
        TElement[] buffer = ArrayPool<TElement>.Shared.Rent(SmallCollectionLimit);
        try
        {
            using IEnumerator<TElement> enumerator = value.GetEnumerator();
            int count = 0;
            while (enumerator.MoveNext())
            {
                if (count == SmallCollectionLimit)
                {
                    return IsUniqueLarge(new ReadOnlySpan<TElement>(buffer, 0, count), enumerator);
                }

                buffer[count++] = enumerator.Current;
            }

            return IsUnique(new ReadOnlySpan<TElement>(buffer, 0, count));
        }
        finally
        {
            ArrayPool<TElement>.Shared.Return(buffer, RuntimeHelpers.IsReferenceOrContainsReferences<TElement>());
        }
    }

    private static bool IsUniqueLarge<TElement>(ReadOnlySpan<TElement> seen, IEnumerator<TElement>? rest)
    {
        var set = new HashSet<TElement>(EqualityComparer<TElement>.Default);
        foreach (TElement element in seen)
        {
            if (!set.Add(element))
            {
                return false;
            }
        }

        if (rest is not null)
        {
            if (!set.Add(rest.Current))
            {
                return false;
            }

            while (rest.MoveNext())
            {
                if (!set.Add(rest.Current))
                {
                    return false;
                }
            }
        }

        return true;
    }

    private static bool AreKeysUnique<TElement, TKey>(ReadOnlySpan<TElement> elements, Func<TElement, TKey> keySelector)
    {
        if (elements.Length > SmallCollectionLimit)
        {
            var set = new HashSet<TKey>(EqualityComparer<TKey>.Default);
            foreach (TElement element in elements)
            {
                if (!set.Add(keySelector(element)))
                {
                    return false;
                }
            }

            return true;
        }

        TKey[] keys = ArrayPool<TKey>.Shared.Rent(SmallCollectionLimit);
        try
        {
            for (int i = 0; i < elements.Length; i++)
            {
                keys[i] = keySelector(elements[i]);
            }

            return IsUnique(new ReadOnlySpan<TKey>(keys, 0, elements.Length));
        }
        finally
        {
            ArrayPool<TKey>.Shared.Return(keys, RuntimeHelpers.IsReferenceOrContainsReferences<TKey>());
        }
    }

    private static bool AreKeysUniqueSmall<TList, TElement, TKey>(TList elements, Func<TElement, TKey> keySelector)
        where TList : IReadOnlyList<TElement>
    {
        int count = elements.Count;
        TKey[] keys = ArrayPool<TKey>.Shared.Rent(SmallCollectionLimit);
        try
        {
            for (int i = 0; i < count; i++)
            {
                keys[i] = keySelector(elements[i]);
            }

            return IsUnique(new ReadOnlySpan<TKey>(keys, 0, count));
        }
        finally
        {
            ArrayPool<TKey>.Shared.Return(keys, RuntimeHelpers.IsReferenceOrContainsReferences<TKey>());
        }
    }

    private static bool AreKeysUniqueSequence<TElement, TKey>(IEnumerable<TElement> value, Func<TElement, TKey> keySelector)
    {
        TKey[] keys = ArrayPool<TKey>.Shared.Rent(SmallCollectionLimit);
        try
        {
            using IEnumerator<TElement> enumerator = value.GetEnumerator();
            int count = 0;
            while (enumerator.MoveNext())
            {
                if (count == SmallCollectionLimit)
                {
                    return AreKeysUniqueLarge(new ReadOnlySpan<TKey>(keys, 0, count), enumerator, keySelector);
                }

                keys[count++] = keySelector(enumerator.Current);
            }

            return IsUnique(new ReadOnlySpan<TKey>(keys, 0, count));
        }
        finally
        {
            ArrayPool<TKey>.Shared.Return(keys, RuntimeHelpers.IsReferenceOrContainsReferences<TKey>());
        }
    }

    private static bool AreKeysUniqueLarge<TElement, TKey>(ReadOnlySpan<TKey> seen, IEnumerator<TElement> rest, Func<TElement, TKey> keySelector)
    {
        var set = new HashSet<TKey>(EqualityComparer<TKey>.Default);
        foreach (TKey key in seen)
        {
            if (!set.Add(key))
            {
                return false;
            }
        }

        if (!set.Add(keySelector(rest.Current)))
        {
            return false;
        }

        while (rest.MoveNext())
        {
            if (!set.Add(keySelector(rest.Current)))
            {
                return false;
            }
        }

        return true;
    }

    private readonly struct ReadOnlyListAdapter<TElement>(IList<TElement> list) : IReadOnlyList<TElement>
    {
        public int Count => list.Count;

        public TElement this[int index] => list[index];

        public IEnumerator<TElement> GetEnumerator() => list.GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => list.GetEnumerator();
    }
}
