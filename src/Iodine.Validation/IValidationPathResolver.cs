using System;
using System.Diagnostics.CodeAnalysis;

namespace Iodine.Validation;

/// <summary>
/// Maps the path of a validation issue back to the object and member it was reported on.
/// </summary>
/// <typeparam name="T">The type of the validated value.</typeparam>
/// <remarks>
/// <para>
/// Every generated validator implements this interface. UI integrations use it to show an issue next to the control bound
/// to the member, such as Blazor's <c>FieldIdentifier</c>. The mapping uses the validator's own structure, so it works with
/// every <see cref="PathNaming"/>, without reflection, and is safe to trim and compile ahead of time.
/// </para>
/// <para>
/// Resolution reads the current state of the validated instance: call it with the instance that was validated, before
/// the instance changes, so indexes and keys still point at the same elements.
/// </para>
/// </remarks>
public interface IValidationPathResolver<T>
{
    /// <summary>
    /// Finds the object and member that an issue's path points to.
    /// </summary>
    /// <param name="instance">The value that was validated.</param>
    /// <param name="path">The issue's path, such as <c>Lines[2].Sku</c>; empty for the root.</param>
    /// <param name="owner">The object that holds the member, such as the third line; <see langword="null"/> when the path can't be resolved.</param>
    /// <param name="member">
    /// The name of the member in source, such as <c>Sku</c>; an empty string for an issue about <paramref name="owner"/> as a
    /// whole; <see langword="null"/> when the path can't be resolved.
    /// </param>
    /// <returns>
    /// <see langword="true"/> when the path was resolved; <see langword="false"/> when it doesn't point at a member, for
    /// example because a rule's value is computed, or an element no longer exists.
    /// </returns>
    /// <remarks>
    /// An issue reported on an element of a collection, rather than on a member of the element, resolves to the collection's
    /// member, such as <c>Tags</c> for <c>Tags[2]</c>. A value-type owner is returned boxed.
    /// </remarks>
    bool TryResolvePath(in T instance, ReadOnlySpan<char> path, [NotNullWhen(true)] out object? owner, [NotNullWhen(true)] out string? member);
}
