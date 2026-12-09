using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace Iodine.Validation;

internal static class CollectionCount
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool TryGetCount<TElement>(IEnumerable<TElement> value, out int count)
    {
        if (value is TElement[] array)
        {
            count = array.Length;
            return true;
        }

        if (value is List<TElement> list)
        {
            count = list.Count;
            return true;
        }

        return TryGetCountSlow(value, out count);
    }

    public static int CountUpTo<TElement>(IEnumerable<TElement> value, int limit)
    {
        if (TryGetCount(value, out int count))
        {
            return count;
        }

        count = 0;
        using IEnumerator<TElement> enumerator = value.GetEnumerator();
        while (count < limit && enumerator.MoveNext())
        {
            count++;
        }

        return count;
    }

    public static bool HasAny<TElement>(IEnumerable<TElement> value) => CountUpTo(value, 1) > 0;

    private static bool TryGetCountSlow<TElement>(IEnumerable<TElement> value, out int count)
    {
        switch (value)
        {
            case ICollection<TElement> collection:
                count = collection.Count;
                return true;
            case IReadOnlyCollection<TElement> readOnlyCollection:
                count = readOnlyCollection.Count;
                return true;
            case ICollection nonGeneric:
                count = nonGeneric.Count;
                return true;
            default:
                count = 0;
                return false;
        }
    }
}
