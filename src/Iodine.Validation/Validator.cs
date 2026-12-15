using System.Threading.Tasks;

namespace Iodine.Validation;

/// <summary>
/// Provides the base class for source-generated validators of <typeparamref name="T"/>.
/// </summary>
/// <typeparam name="T">The type of the value to validate.</typeparam>
/// <remarks>
/// Declare rules in a static or instance <c>void Rules(RuleSet&lt;T&gt; r)</c> method. The source generator reads that method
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

    /// <summary>
    /// Pairs a value with the result of its validation, which holds the value's proof when the result is valid.
    /// </summary>
    /// <param name="value">The value that was validated.</param>
    /// <param name="result">The result of validating <paramref name="value"/>.</param>
    /// <returns>The result paired with the value.</returns>
    protected static ValidationResult<T> SealIfValid(in T value, ValidationResult result) => new(value, result);

    /// <summary>
    /// Pairs a value with the result of its pending validation, which holds the value's proof when the result is valid.
    /// </summary>
    /// <param name="value">The value being validated.</param>
    /// <param name="pending">The pending validation of <paramref name="value"/>.</param>
    /// <returns>The result paired with the value; completed synchronously when <paramref name="pending"/> is.</returns>
    protected static ValueTask<ValidationResult<T>> SealIfValidAsync(T value, ValueTask<ErrorCollector> pending)
    {
        if (pending.IsCompletedSuccessfully)
        {
            return new ValueTask<ValidationResult<T>>(new ValidationResult<T>(value, pending.Result.ToResult()));
        }

        return Await(value, pending);

        static async ValueTask<ValidationResult<T>> Await(T value, ValueTask<ErrorCollector> pending) =>
            new(value, (await pending.ConfigureAwait(false)).ToResult());
    }
}
