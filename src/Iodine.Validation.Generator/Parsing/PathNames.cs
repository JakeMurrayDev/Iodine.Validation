using System.Text;

namespace Iodine.Validation.Generator;

internal static class PathNames
{
    public static string FromMembers(string memberPath) => memberPath.Replace('.', '_');

    public static string FromPath(string path)
    {
        var name = new StringBuilder(path.Length + 1);
        bool wordStart = true;
        foreach (char c in path)
        {
            if (char.IsLetterOrDigit(c) || c == '_')
            {
                if (name.Length == 0 && char.IsDigit(c))
                {
                    name.Append('_');
                }

                name.Append(wordStart ? char.ToUpperInvariant(c) : c);
                wordStart = false;
            }
            else
            {
                if (name.Length != 0 && name[name.Length - 1] != '_')
                {
                    name.Append('_');
                }

                wordStart = true;
            }
        }

        while (name.Length != 0 && name[name.Length - 1] == '_')
        {
            name.Length--;
        }

        return name.ToString();
    }

    public static string? LastSegment(string path)
    {
        string trimmed = path;
        while (trimmed.Length != 0 && trimmed[trimmed.Length - 1] == ']' && trimmed.LastIndexOf('[') is var open and >= 0)
        {
            trimmed = trimmed.Substring(0, open);
        }

        string segment = trimmed.Substring(trimmed.LastIndexOf('.') + 1);
        return segment.Length == 0 ? null : segment;
    }
}
