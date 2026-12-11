using System;
using System.Collections.Generic;

namespace Iodine.Validation;

/// <summary>
/// Represents a value of <typeparamref name="T"/> that has passed validation.
/// </summary>
/// <typeparam name="T">The type of the validated value.</typeparam>
/// <remarks>
/// Only a <see cref="Validator{T}"/> can create an instance, so a parameter of this type proves that its value was validated.
/// The proof is only as strong as <typeparamref name="T"/> is immutable.
/// Two proofs are equal when their values are equal by <see cref="EqualityComparer{T}.Default"/>.
/// </remarks>
public readonly struct Validated<T> : IEquatable<Validated<T>>
{
    internal Validated(T value) => Value = value;

    /// <summary>
    /// Gets the validated value.
    /// </summary>
    public T Value { get; }

    /// <summary>
    /// Determines whether two proofs are equal.
    /// </summary>
    /// <param name="left">The first proof.</param>
    /// <param name="right">The second proof.</param>
    /// <returns><see langword="true"/> if the proofs hold equal values; otherwise, <see langword="false"/>.</returns>
    public static bool operator ==(Validated<T> left, Validated<T> right) => left.Equals(right);

    /// <summary>
    /// Determines whether two proofs are not equal.
    /// </summary>
    /// <param name="left">The first proof.</param>
    /// <param name="right">The second proof.</param>
    /// <returns><see langword="true"/> if the proofs hold different values; otherwise, <see langword="false"/>.</returns>
    public static bool operator !=(Validated<T> left, Validated<T> right) => !left.Equals(right);

    /// <inheritdoc/>
    /// <remarks>
    /// Compares the values with <see cref="EqualityComparer{T}.Default"/>, so it allocates nothing unless
    /// <typeparamref name="T"/> is a value type that doesn't implement <see cref="IEquatable{T}"/>.
    /// </remarks>
    public bool Equals(Validated<T> other) => EqualityComparer<T>.Default.Equals(Value, other.Value);

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is Validated<T> other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode() => Value is null ? 0 : EqualityComparer<T>.Default.GetHashCode(Value);
}
