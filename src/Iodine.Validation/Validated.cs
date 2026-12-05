namespace Iodine.Validation;

/// <summary>
/// Proof that <see cref="Value"/> passed validation. Constructible only by a <see cref="Validator{T}"/> (ADR 0015).
/// </summary>
/// <typeparam name="T">The validated type.</typeparam>
public readonly struct Validated<T>
{
    internal Validated(T value) => Value = value;

    /// <summary>Gets the validated value.</summary>
    public T Value { get; }
}
