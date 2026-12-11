using System;

namespace Iodine.Validation;

/// <summary>
/// Enumerates the issues of a result at one exact path, of every severity, in the order they were found. Allocates nothing.
/// </summary>
/// <remarks>
/// Returned by <see cref="ValidationResult.ErrorsFor(string)"/> for use with <see langword="foreach"/>. The enumerator is
/// its own enumerable and reads the result's issues in place.
/// </remarks>
public ref struct PathErrorEnumerator
{
    private readonly ReadOnlySpan<ValidationError> _errors;
    private readonly string _path;
    private int _index;

    internal PathErrorEnumerator(ReadOnlySpan<ValidationError> errors, string path)
    {
        _errors = errors;
        _path = path;
        _index = -1;
    }

    /// <summary>
    /// Gets the issue at the current position of the enumerator.
    /// </summary>
    public readonly ref readonly ValidationError Current => ref _errors[_index];

    /// <summary>
    /// Returns the enumerator itself, so a <see langword="foreach"/> loop can enumerate it.
    /// </summary>
    /// <returns>This enumerator.</returns>
    public readonly PathErrorEnumerator GetEnumerator() => this;

    /// <summary>
    /// Advances the enumerator to the next issue at the path.
    /// </summary>
    /// <returns><see langword="true"/> if the enumerator advanced to an issue; <see langword="false"/> if no issue is left.</returns>
    public bool MoveNext()
    {
        while (++_index < _errors.Length)
        {
            if (string.Equals(_errors[_index].Path, _path, StringComparison.Ordinal))
            {
                return true;
            }
        }

        _index = _errors.Length;
        return false;
    }
}
