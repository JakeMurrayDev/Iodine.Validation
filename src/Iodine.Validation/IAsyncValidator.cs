using System.Threading;
using System.Threading.Tasks;

namespace Iodine.Validation;

/// <summary>
/// Validates values of <typeparamref name="T"/> asynchronously. Every generated validator implements it, so code that
/// accepts both synchronous and asynchronous validators depends on this interface.
/// </summary>
/// <typeparam name="T">The type of the value to validate.</typeparam>
/// <remarks>
/// A validator without async rules completes every call synchronously and allocates nothing for it. A validator with
/// async rules implements only this interface, never <see cref="IValidator{T}"/>, so it can't be called synchronously.
/// </remarks>
public interface IAsyncValidator<T>
{
    /// <summary>
    /// Validates <paramref name="value"/> with the default rule set and collects every issue.
    /// </summary>
    /// <param name="value">The value to validate.</param>
    /// <param name="cancellationToken">The token that cancels the async rules.</param>
    /// <returns>The result of the validation.</returns>
    ValueTask<ValidationResult> ValidateAsync(T value, CancellationToken cancellationToken = default);

    /// <summary>
    /// Determines whether <paramref name="value"/> passes the default rule set.
    /// </summary>
    /// <param name="value">The value to validate.</param>
    /// <param name="cancellationToken">The token that cancels the async rules.</param>
    /// <returns><see langword="true"/> if the value is valid; otherwise, <see langword="false"/>.</returns>
    ValueTask<bool> IsValidAsync(T value, CancellationToken cancellationToken = default);

    /// <summary>
    /// Validates <paramref name="value"/> with the default rule set and, when it's valid, creates its proof.
    /// </summary>
    /// <param name="value">The value to validate.</param>
    /// <param name="cancellationToken">The token that cancels the async rules.</param>
    /// <returns>The result of the validation, from which <see cref="ValidationResult{T}.TryGetValidated"/> gets the proof.</returns>
    ValueTask<ValidationResult<T>> TryValidateAsync(T value, CancellationToken cancellationToken = default);
}
