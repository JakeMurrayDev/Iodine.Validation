namespace Iodine.Validation;

/// <summary>
/// Provides the base class for source-generated validators of <typeparamref name="T"/>.
/// </summary>
/// <typeparam name="T">The type of the value to validate.</typeparam>
/// <remarks>
/// Declare rules in a <c>static void Rules(RuleSet&lt;T&gt; r)</c> method. The source generator reads that method
/// at compile time and implements validation from it; the method itself never runs.
/// </remarks>
public abstract class Validator<T>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="Validator{T}"/> class.
    /// </summary>
    protected Validator()
    {
    }

    /// <summary>
    /// Creates a <see cref="Validated{T}"/> proof for a value that has passed validation.
    /// </summary>
    /// <param name="value">The value that has passed validation.</param>
    /// <returns>A <see cref="Validated{T}"/> that wraps <paramref name="value"/>.</returns>
    protected static Validated<T> Seal(in T value) => new(value);
}
