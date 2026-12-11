using System;
using System.Collections.Generic;

namespace Iodine.Validation;

/// <summary>
/// Represents the outcome of a validation of a value of <typeparamref name="T"/>, with the proof that the value is valid
/// when it is.
/// </summary>
/// <typeparam name="T">The type of the validated value.</typeparam>
/// <remarks>
/// Async methods can't have <see langword="out"/> parameters, so <see cref="IAsyncValidator{T}.TryValidateAsync"/>
/// returns this structure instead.
/// Two results are equal when their values are equal by <see cref="EqualityComparer{T}.Default"/> and their
/// <see cref="Result"/>s are equal.
/// </remarks>
public readonly struct ValidationResult<T> : IEquatable<ValidationResult<T>>
{
    private readonly T _value;

    internal ValidationResult(T value, ValidationResult result)
    {
        _value = value;
        Result = result;
    }

    /// <summary>
    /// Gets the result of the validation.
    /// </summary>
    public ValidationResult Result { get; }

    /// <summary>
    /// Gets a value indicating whether the validation produced no issue of <see cref="Severity.Error"/>.
    /// </summary>
    public bool IsValid => Result.IsValid;

    /// <summary>
    /// Gets every issue the validation produced, of every severity.
    /// </summary>
    public ReadOnlySpan<ValidationError> Errors => Result.Errors;

    /// <summary>
    /// Gets the first issue at exactly <paramref name="path"/>.
    /// </summary>
    /// <param name="path">The path, such as <c>Lines[2].Sku</c>; an empty string for the root.</param>
    /// <param name="error">When this method returns <see langword="true"/>, the first issue at <paramref name="path"/>.</param>
    /// <returns><see langword="true"/> if an issue is at <paramref name="path"/>; otherwise, <see langword="false"/>.</returns>
    /// <remarks>Counts issues of every severity, as <see cref="ValidationResult.TryGetFirst"/> does. Allocates nothing.</remarks>
    public bool TryGetFirst(string path, out ValidationError error) => Result.TryGetFirst(path, out error);

    /// <summary>
    /// Determines whether any issue is at exactly <paramref name="path"/>.
    /// </summary>
    /// <param name="path">The path, such as <c>Lines[2].Sku</c>; an empty string for the root.</param>
    /// <returns><see langword="true"/> if an issue of any severity is at <paramref name="path"/>; otherwise, <see langword="false"/>.</returns>
    /// <remarks>Counts issues of every severity, as <see cref="ValidationResult.HasErrors"/> does. Allocates nothing.</remarks>
    public bool HasErrors(string path) => Result.HasErrors(path);

    /// <summary>
    /// Enumerates the issues at exactly <paramref name="path"/>.
    /// </summary>
    /// <param name="path">The path, such as <c>Lines[2].Sku</c>; an empty string for the root.</param>
    /// <returns>An enumerator, for use with <see langword="foreach"/>, of the issues at <paramref name="path"/>, of every severity.</returns>
    /// <remarks>Allocates nothing; see <see cref="ValidationResult.ErrorsFor"/>.</remarks>
    public PathErrorEnumerator ErrorsFor(string path) => Result.ErrorsFor(path);

    /// <summary>
    /// Gets the proof that the value is valid, if it is.
    /// </summary>
    /// <param name="validated">When this method returns <see langword="true"/>, the proof that the value is valid.</param>
    /// <returns><see langword="true"/> if the value is valid; otherwise, <see langword="false"/>.</returns>
    public bool TryGetValidated(out Validated<T> validated)
    {
        if (Result.IsValid)
        {
            validated = new Validated<T>(_value);
            return true;
        }

        validated = default;
        return false;
    }

    /// <summary>
    /// Determines whether two results are equal.
    /// </summary>
    /// <param name="left">The first result.</param>
    /// <param name="right">The second result.</param>
    /// <returns><see langword="true"/> if the results hold equal values and the same outcome; otherwise, <see langword="false"/>.</returns>
    public static bool operator ==(ValidationResult<T> left, ValidationResult<T> right) => left.Equals(right);

    /// <summary>
    /// Determines whether two results are not equal.
    /// </summary>
    /// <param name="left">The first result.</param>
    /// <param name="right">The second result.</param>
    /// <returns><see langword="true"/> if the results hold different values or outcomes; otherwise, <see langword="false"/>.</returns>
    public static bool operator !=(ValidationResult<T> left, ValidationResult<T> right) => !left.Equals(right);

    /// <inheritdoc/>
    /// <remarks>
    /// Compares the values with <see cref="EqualityComparer{T}.Default"/> and the results with
    /// <see cref="ValidationResult.Equals(ValidationResult)"/>. Allocates nothing unless <typeparamref name="T"/> is a value type
    /// that doesn't implement <see cref="IEquatable{T}"/>.
    /// </remarks>
    public bool Equals(ValidationResult<T> other) =>
        Result.Equals(other.Result) && EqualityComparer<T>.Default.Equals(_value, other._value);

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is ValidationResult<T> other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode() =>
        HashCode.Combine(Result.GetHashCode(), _value is null ? 0 : EqualityComparer<T>.Default.GetHashCode(_value));
}
