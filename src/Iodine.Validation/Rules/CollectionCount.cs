using System.Collections;
using System.Collections.Generic;

namespace Iodine.Validation;

internal static class CollectionCount
{
    public static bool TryGetCount<TElement>(IEnumerable<TElement> value, out int count)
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
}
