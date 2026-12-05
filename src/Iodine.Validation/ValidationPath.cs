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
    public static string Index(string collection, int index) =>
        string.Concat(collection, "[", index.ToString(CultureInfo.InvariantCulture), "]");
}
