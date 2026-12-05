namespace Iodine.Validation;

/// <summary>
/// Base class for generated validators. Declare rules in a <c>static void Rules(RuleSet&lt;T&gt; r)</c> method;
/// the source generator implements validation from it (ADR 0001, 0005).
/// </summary>
/// <typeparam name="T">The validated type.</typeparam>
public abstract class Validator<T>
{
    /// <summary>Initializes a new instance of the <see cref="Validator{T}"/> class.</summary>
    protected Validator()
    {
    }

    /// <summary>
    /// Creates a <see cref="Validated{T}"/> proof. Only validators (and their generated code) can call this (ADR 0015).
    /// </summary>
    /// <param name="value">A value that has passed validation.</param>
    /// <returns>The proof wrapper.</returns>
    protected static Validated<T> Seal(in T value) => new(value);
}
