using System;
using System.Buffers;
using System.ComponentModel;
using System.Threading.Tasks;

namespace Iodine.Validation;

/// <summary>
/// Runs the elements of a collection with at most a fixed number pending at once, and merges their issues in element order.
/// </summary>
/// <remarks>
/// This API supports the Iodine.Validation infrastructure and is not intended to be used directly from your code.
/// The pending elements live in a buffer rented from <see cref="ArrayPool{T}.Shared"/>; call <see cref="Release"/> when done.
/// </remarks>
[EditorBrowsable(EditorBrowsableState.Never)]
public struct ParallelWindow
{
    private readonly int _maxDegree;
    private ValueTask<ErrorCollector>[]? _pending;
    private ParallelJoin _join;
    private int _started;
    private int _awaited;

    /// <summary>
    /// Initializes a new instance of the <see cref="ParallelWindow"/> structure.
    /// </summary>
    /// <param name="collector">The collector that receives the issues.</param>
    /// <param name="maxDegree">The most elements pending at once.</param>
    public ParallelWindow(in ErrorCollector collector, int maxDegree)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxDegree);
        _maxDegree = maxDegree;
        _pending = ArrayPool<ValueTask<ErrorCollector>>.Shared.Rent(maxDegree);
        _join = new ParallelJoin(in collector);
        _started = 0;
        _awaited = 0;
    }

    /// <summary>
    /// Gets the number of elements started so far, which is the index of the next element.
    /// </summary>
    public readonly int Started => _started;

    /// <summary>
    /// Gets a value indicating whether the window is full, so the oldest element must be awaited before the next starts.
    /// </summary>
    public readonly bool IsFull => _started - _awaited == _maxDegree;

    /// <summary>
    /// Awaits the oldest pending element and merges its issues.
    /// </summary>
    /// <param name="window">The window.</param>
    /// <returns>The window with one fewer pending element.</returns>
    public static ValueTask<ParallelWindow> AwaitOldestAsync(ParallelWindow window)
    {
        ValueTask<ParallelJoin> next = window.JoinOldest();
        if (next.IsCompletedSuccessfully)
        {
            window._join = next.Result;
            return new ValueTask<ParallelWindow>(window);
        }

        return AwaitJoinAsync(window, next);
    }

    /// <summary>
    /// Adds a started element. The window must not be full.
    /// </summary>
    /// <param name="pending">The started element.</param>
    public void Add(ValueTask<ErrorCollector> pending)
    {
        _pending![_started % _maxDegree] = pending;
        _started++;
    }

    /// <summary>
    /// Awaits every pending element and gets the merged issues, or throws the first exception an element threw.
    /// </summary>
    /// <param name="window">The window.</param>
    /// <returns>The collector with the issues of every element, in element order.</returns>
    public static ValueTask<ErrorCollector> CompleteAsync(ParallelWindow window)
    {
        while (window._awaited < window._started)
        {
            ValueTask<ParallelJoin> next = window.JoinOldest();
            if (!next.IsCompletedSuccessfully)
            {
                return CompleteSlowAsync(window, next);
            }

            window._join = next.Result;
        }

        return new ValueTask<ErrorCollector>(window._join.Complete());
    }

    /// <summary>
    /// Returns the buffer to the pool.
    /// </summary>
    public void Release()
    {
        if (_pending is not null)
        {
            ArrayPool<ValueTask<ErrorCollector>>.Shared.Return(_pending, clearArray: true);
            _pending = null;
        }
    }

    private static async ValueTask<ParallelWindow> AwaitJoinAsync(ParallelWindow window, ValueTask<ParallelJoin> next)
    {
        window._join = await next.ConfigureAwait(false);
        return window;
    }

    private static async ValueTask<ErrorCollector> CompleteSlowAsync(ParallelWindow window, ValueTask<ParallelJoin> next)
    {
        window._join = await next.ConfigureAwait(false);
        while (window._awaited < window._started)
        {
            window._join = await window.JoinOldest().ConfigureAwait(false);
        }

        return window._join.Complete();
    }

    private ValueTask<ParallelJoin> JoinOldest()
    {
        int slot = _awaited % _maxDegree;
        ValueTask<ErrorCollector> pending = _pending![slot];
        _pending[slot] = default;
        _awaited++;
        return ParallelJoin.NextAsync(_join, pending);
    }
}
