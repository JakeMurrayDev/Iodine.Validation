using System;
using System.ComponentModel;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Threading.Tasks;

namespace Iodine.Validation;

/// <summary>
/// Awaits async rule chains that were started together, one at a time in declaration order, and merges their issues.
/// </summary>
/// <remarks>
/// This API supports the Iodine.Validation infrastructure and is not intended to be used directly from your code.
/// Every started chain is awaited exactly once, even after one fails or throws, so no work is left running unobserved.
/// </remarks>
[EditorBrowsable(EditorBrowsableState.Never)]
public struct ParallelJoin
{
    private readonly int _errorStart;
    private readonly CancellationTokenSource? _stopping;
    private ErrorCollector _collector;
    private ExceptionDispatchInfo? _exception;
    private StopState _stop;

    private enum StopState : byte
    {
        Running,
        AlreadyCanceled,
        CanceledByJoin,
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ParallelJoin"/> structure.
    /// </summary>
    /// <remarks>The join keeps the issues of every chain.</remarks>
    /// <param name="collector">The collector that receives the issues.</param>
    public ParallelJoin(in ErrorCollector collector)
    {
        _collector = collector;
        _errorStart = 0;
        _stopping = null;
        _exception = null;
        _stop = StopState.Running;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ParallelJoin"/> structure.
    /// </summary>
    /// <remarks>The join keeps the issues up to the first chain with an error, then cancels the rest.</remarks>
    /// <param name="collector">The collector that receives the issues.</param>
    /// <param name="errorStart">The number of errors the validator started with.</param>
    /// <param name="stopping">The source whose token the chains received; canceled when the first error is merged.</param>
    public ParallelJoin(in ErrorCollector collector, int errorStart, CancellationTokenSource stopping)
    {
        ArgumentNullException.ThrowIfNull(stopping);
        _collector = collector;
        _errorStart = errorStart;
        _stopping = stopping;
        _exception = null;
        _stop = StopState.Running;
    }

    /// <summary>
    /// Gets a value indicating whether a chain produced an error and the validator stops on its first failure.
    /// </summary>
    public readonly bool Stopped => _stop != StopState.Running;

    /// <summary>
    /// Awaits the next started chain and merges its issues.
    /// </summary>
    /// <param name="join">The join so far.</param>
    /// <param name="pending">The chain, or <see langword="default"/> for a chain that didn't start.</param>
    /// <returns>The join with the chain merged.</returns>
    public static ValueTask<ParallelJoin> NextAsync(ParallelJoin join, ValueTask<ErrorCollector> pending)
    {
        if (pending.IsCompletedSuccessfully)
        {
            join.Accept(pending.Result);
            return new ValueTask<ParallelJoin>(join);
        }

        return AwaitAsync(join, pending);
    }

    private static async ValueTask<ParallelJoin> AwaitAsync(ParallelJoin join, ValueTask<ErrorCollector> pending)
    {
        try
        {
            join.Accept(await pending.ConfigureAwait(false));
        }
        catch (OperationCanceledException exception) when (join._stop == StopState.CanceledByJoin && exception.CancellationToken == join._stopping!.Token)
        {
        }
        catch (Exception exception)
        {
            join._exception ??= ExceptionDispatchInfo.Capture(exception);
        }

        return join;
    }

    private void Accept(in ErrorCollector issues)
    {
        if (Stopped || _exception is not null)
        {
            return;
        }

        _collector.Append(in issues);
        if (_stopping is not null && _collector.ErrorCount != _errorStart)
        {
            _stop = _stopping.IsCancellationRequested ? StopState.AlreadyCanceled : StopState.CanceledByJoin;
            if (_stop == StopState.CanceledByJoin)
            {
                _stopping.Cancel();
            }
        }
    }

    /// <summary>
    /// Gets the merged issues, or throws the first exception a chain threw.
    /// </summary>
    /// <returns>The collector with the issues of every merged chain.</returns>
    public readonly ErrorCollector Complete()
    {
        _exception?.Throw();
        return _collector;
    }
}
