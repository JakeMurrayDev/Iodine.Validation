namespace Iodine.Validation;

/// <summary>
/// Represents a value of <typeparamref name="T"/> that has passed validation.
/// </summary>
/// <typeparam name="T">The type of the validated value.</typeparam>
/// <remarks>
/// Only a <see cref="Validator{T}"/> can create an instance, so a parameter of this type proves that its value was validated.
/// The proof is only as strong as <typeparamref name="T"/> is immutable.
/// </remarks>
public readonly struct Validated<T>
{
    internal Validated(T value) => Value = value;

    /// <summary>
    /// Gets the validated value.
    /// </summary>
    public T Value { get; }
}
