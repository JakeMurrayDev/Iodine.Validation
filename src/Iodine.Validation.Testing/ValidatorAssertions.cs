using System;
using System.Threading;
using System.Threading.Tasks;

namespace Iodine.Validation.Testing;

/// <summary>
/// Provides assertions that run an <see cref="IValidator{T}"/> or an <see cref="IAsyncValidator{T}"/> and work with any test framework.
/// </summary>
public static class ValidatorAssertions
{
    /// <summary>
    /// Asserts that <paramref name="validator"/> accepts <paramref name="value"/>, and returns the proof that it was validated.
    /// </summary>
    /// <typeparam name="T">The type of the validated value.</typeparam>
    /// <param name="validator">The validator to run.</param>
    /// <param name="value">The value to validate.</param>
    /// <returns>The validated value.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="validator"/> is <see langword="null"/>.</exception>
    /// <exception cref="ValidationAssertionException">The validation produced an issue of <see cref="Severity.Error"/>.</exception>
    /// <remarks>
    /// The value is validated with <see cref="IValidator{T}.TryValidate"/>, so only the default rule set runs. Warnings and info issues are allowed.
    /// </remarks>
    public static Validated<T> ShouldAccept<T>(this IValidator<T> validator, in T value)
    {
        ArgumentNullException.ThrowIfNull(validator);

        if (validator.TryValidate(value, out Validated<T> validated, out ValidationResult result))
        {
            return validated;
        }

        ValidationError[] all = result.Errors.ToArray();
        int errors = 0;
        foreach (ValidationError issue in all)
        {
            if (issue.Severity == Severity.Error)
            {
                errors++;
            }
        }

        throw IssueText.Failure("Expected the value to be valid, but found " + IssueText.Count(errors, "error") + ".", all);
    }

    /// <summary>
    /// Asserts that <paramref name="validator"/> rejects <paramref name="value"/>, and returns the result for further assertions.
    /// </summary>
    /// <typeparam name="T">The type of the validated value.</typeparam>
    /// <param name="validator">The validator to run.</param>
    /// <param name="value">The value to validate.</param>
    /// <returns>The result of the validation, which has at least one issue of <see cref="Severity.Error"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="validator"/> is <see langword="null"/>.</exception>
    /// <exception cref="ValidationAssertionException">The validation produced no issue of <see cref="Severity.Error"/>.</exception>
    /// <remarks>The value is validated with <see cref="IValidator{T}.Validate"/>, so only the default rule set runs.</remarks>
    public static ValidationResult ShouldReject<T>(this IValidator<T> validator, in T value)
    {
        ArgumentNullException.ThrowIfNull(validator);

        ValidationResult result = validator.Validate(value);
        if (result.IsValid)
        {
            throw IssueText.Failure("Expected the value to be invalid, but found no errors.", result.Errors.ToArray());
        }

        return result;
    }

    /// <summary>
    /// Asserts that <paramref name="validator"/> accepts <paramref name="value"/>, and returns the proof that it was validated.
    /// </summary>
    /// <typeparam name="T">The type of the validated value.</typeparam>
    /// <param name="validator">The validator to run.</param>
    /// <param name="value">The value to validate.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>The validated value.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="validator"/> is <see langword="null"/>.</exception>
    /// <exception cref="ValidationAssertionException">The validation produced an issue of <see cref="Severity.Error"/>.</exception>
    /// <remarks>
    /// The value is validated with <see cref="IAsyncValidator{T}.TryValidateAsync"/>, so only the default rule set runs. Warnings and info issues are allowed.
    /// </remarks>
    public static async ValueTask<Validated<T>> ShouldAcceptAsync<T>(this IAsyncValidator<T> validator, T value, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(validator);

        ValidationResult<T> result = await validator.TryValidateAsync(value, cancellationToken).ConfigureAwait(false);
        if (result.TryGetValidated(out Validated<T> validated))
        {
            return validated;
        }

        ValidationError[] all = result.Errors.ToArray();
        int errors = 0;
        foreach (ValidationError issue in all)
        {
            if (issue.Severity == Severity.Error)
            {
                errors++;
            }
        }

        throw IssueText.Failure("Expected the value to be valid, but found " + IssueText.Count(errors, "error") + ".", all);
    }

    /// <summary>
    /// Asserts that <paramref name="validator"/> rejects <paramref name="value"/>, and returns the result for further assertions.
    /// </summary>
    /// <typeparam name="T">The type of the validated value.</typeparam>
    /// <param name="validator">The validator to run.</param>
    /// <param name="value">The value to validate.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>The result of the validation, which has at least one issue of <see cref="Severity.Error"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="validator"/> is <see langword="null"/>.</exception>
    /// <exception cref="ValidationAssertionException">The validation produced no issue of <see cref="Severity.Error"/>.</exception>
    /// <remarks>The value is validated with <see cref="IAsyncValidator{T}.ValidateAsync"/>, so only the default rule set runs.</remarks>
    public static async ValueTask<ValidationResult> ShouldRejectAsync<T>(this IAsyncValidator<T> validator, T value, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(validator);

        ValidationResult result = await validator.ValidateAsync(value, cancellationToken).ConfigureAwait(false);
        if (result.IsValid)
        {
            throw IssueText.Failure("Expected the value to be invalid, but found no errors.", result.Errors.ToArray());
        }

        return result;
    }
}
