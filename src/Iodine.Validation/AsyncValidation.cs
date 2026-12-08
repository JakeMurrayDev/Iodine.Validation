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
    /// Prefixes the paths of the issues that a validation added once its collector is complete.
    /// </summary>
    /// <param name="pending">The pending validation.</param>
    /// <param name="start">The number of issues in the collector before the validation started.</param>
    /// <param name="prefix">The path to prefix to the paths of the added issues.</param>
    /// <returns>The collector with the paths prefixed; completed synchronously when <paramref name="pending"/> is.</returns>
    public static ValueTask<ErrorCollector> PrefixPathsAsync(ValueTask<ErrorCollector> pending, int start, string prefix)
    {
        if (pending.IsCompletedSuccessfully)
        {
            return new ValueTask<ErrorCollector>(Prefix(pending.Result, start, prefix));
        }

        return Await(pending, start, prefix);

        static async ValueTask<ErrorCollector> Await(ValueTask<ErrorCollector> pending, int start, string prefix) =>
            Prefix(await pending.ConfigureAwait(false), start, prefix);

        static ErrorCollector Prefix(ErrorCollector collector, int start, string prefix)
        {
            if (collector.Count != start)
            {
                collector.PrefixPaths(start, prefix);
            }

            return collector;
        }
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
