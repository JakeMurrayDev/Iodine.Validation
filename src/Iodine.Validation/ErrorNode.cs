using System;
using System.Collections.Generic;

namespace Iodine.Validation;

/// <summary>
/// Represents one segment of an error path, such as <c>Lines</c>, <c>[2]</c> or <c>Sku</c>, with the issues at that location and the segments below it.
/// </summary>
/// <remarks>
/// <see cref="ValidationResult.ToTree"/> builds the tree from the flat list of issues: <c>Lines[2].Sku</c> becomes
/// <c>Lines</c> → <c>[2]</c> → <c>Sku</c>, and <c>Settings["key"]</c> becomes <c>Settings</c> → <c>["key"]</c>.
/// The root node has an empty <see cref="Name"/> and <see cref="Path"/> and holds the issues of the root path.
/// </remarks>
public sealed class ErrorNode
{
    private List<ValidationError>? _errors;
    private List<ErrorNode>? _children;
    private Dictionary<string, ErrorNode>? _childrenByName;

    internal ErrorNode(string name, string path)
    {
        Name = name;
        Path = path;
    }

    /// <summary>
    /// Gets the segment this node represents, such as <c>Lines</c> or <c>[2]</c>; an empty string for the root.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Gets the full path of this node, such as <c>Lines[2]</c>; an empty string for the root.
    /// </summary>
    public string Path { get; }

    /// <summary>
    /// Gets the issues whose path is exactly <see cref="Path"/>, of every severity, in the order they were found.
    /// </summary>
    public IReadOnlyList<ValidationError> Errors => (IReadOnlyList<ValidationError>?)_errors ?? Array.Empty<ValidationError>();

    /// <summary>
    /// Gets the segments below this node, in the order they first appear.
    /// </summary>
    public IReadOnlyList<ErrorNode> Children => (IReadOnlyList<ErrorNode>?)_children ?? Array.Empty<ErrorNode>();

    internal static ErrorNode Build(ReadOnlySpan<ValidationError> errors)
    {
        var root = new ErrorNode(string.Empty, string.Empty);

        foreach (ValidationError error in errors)
        {
            string path = error.Path ?? string.Empty;
            ErrorNode node = root;
            int position = 0;

            while (position < path.Length)
            {
                if (path[position] == '.')
                {
                    position++;
                    continue;
                }

                int end = SegmentEnd(path, position);
                node = node.GetOrAddChild(path, position, end);
                position = end;
            }

            (node._errors ??= []).Add(error);
        }

        return root;
    }

    private static int SegmentEnd(string path, int start)
    {
        if (path[start] != '[')
        {
            int end = start;
            while (end < path.Length && path[end] != '.' && path[end] != '[')
            {
                end++;
            }

            return end;
        }

        int position = start + 1;
        if (position < path.Length && path[position] == '"')
        {
            position++;
            while (position < path.Length && path[position] != '"')
            {
                position += path[position] == '\\' ? 2 : 1;
            }

            position++;
        }

        int close = path.IndexOf(']', Math.Min(position, path.Length));
        return close < 0 ? path.Length : close + 1;
    }

    private ErrorNode GetOrAddChild(string path, int start, int end)
    {
        ReadOnlySpan<char> name = path.AsSpan(start, end - start);
        _childrenByName ??= new Dictionary<string, ErrorNode>(StringComparer.Ordinal);

        Dictionary<string, ErrorNode>.AlternateLookup<ReadOnlySpan<char>> lookup = _childrenByName.GetAlternateLookup<ReadOnlySpan<char>>();
        if (lookup.TryGetValue(name, out ErrorNode? existing))
        {
            return existing;
        }

        var child = new ErrorNode(name.ToString(), path[..end]);
        _childrenByName.Add(child.Name, child);
        (_children ??= []).Add(child);
        return child;
    }
}
