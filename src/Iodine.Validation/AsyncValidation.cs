using System.ComponentModel;
using System.Threading.Tasks;

namespace Iodine.Validation;

/// <summary>
/// Provides helpers that generated async validators call.
/// </summary>
/// <remarks>
/// This API supports the Iodine.Validation infrastructure and is not intended to be used directly from your code.
/// </remarks>
[EditorBrowsable(EditorBrowsableState.Never)]
public static class AsyncValidation
{
    /// <summary>
    /// Creates the result of a validation once its collector is complete.
    /// </summary>
    /// <param name="pending">The pending validation.</param>
    /// <returns>The result of the validation; completed synchronously when <paramref name="pending"/> is.</returns>
    public static ValueTask<ValidationResult> ToResultAsync(ValueTask<ErrorCollector> pending)
    {
        if (pending.IsCompletedSuccessfully)
        {
            return new ValueTask<ValidationResult>(pending.Result.ToResult());
        }

        return Await(pending);

        static async ValueTask<ValidationResult> Await(ValueTask<ErrorCollector> pending) =>
            (await pending.ConfigureAwait(false)).ToResult();
    }

    /// <summary>
    /// Determines whether a validation produced no issue of <see cref="Severity.Error"/> once its collector is complete.
    /// </summary>
    /// <param name="pending">The pending validation.</param>
    /// <returns><see langword="true"/> if the value is valid; completed synchronously when <paramref name="pending"/> is.</returns>
    public static ValueTask<bool> IsValidAsync(ValueTask<ErrorCollector> pending)
    {
        if (pending.IsCompletedSuccessfully)
        {
            return new ValueTask<bool>(pending.Result.ErrorCount == 0);
        }

        return Await(pending);

        static async ValueTask<bool> Await(ValueTask<ErrorCollector> pending) =>
            (await pending.ConfigureAwait(false)).ErrorCount == 0;
    }
}
