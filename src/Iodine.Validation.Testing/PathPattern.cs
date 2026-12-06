namespace Iodine.Validation.Testing;

internal static class PathPattern
{
    private const string AnySegment = "[*]";

    public static bool Matches(string pattern, string path) => MatchLength(pattern, path) == path.Length;

    public static bool MatchesSubtree(string pattern, string path)
    {
        if (pattern.Length == 0)
        {
            return true;
        }

        int length = MatchLength(pattern, path);
        return length == path.Length || (length > 0 && (path[length] == '.' || path[length] == '['));
    }

    private static int MatchLength(string pattern, string path)
    {
        int p = 0;
        int s = 0;
        while (p < pattern.Length)
        {
            if (string.CompareOrdinal(pattern, p, AnySegment, 0, AnySegment.Length) == 0)
            {
                int end = SegmentEnd(path, s);
                if (end < 0)
                {
                    return -1;
                }

                s = end;
                p += AnySegment.Length;
                continue;
            }

            if (s >= path.Length || path[s] != pattern[p])
            {
                return -1;
            }

            p++;
            s++;
        }

        return s;
    }

    private static int SegmentEnd(string path, int start)
    {
        if (start >= path.Length || path[start] != '[')
        {
            return -1;
        }

        bool quoted = false;
        for (int i = start + 1; i < path.Length; i++)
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
                return i + 1;
            }
        }

        return -1;
    }
}
