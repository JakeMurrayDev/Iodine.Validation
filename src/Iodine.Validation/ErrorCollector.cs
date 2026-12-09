using System;
using System.ComponentModel;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Iodine.Validation;

/// <summary>
/// Collects the issues of one validation across a whole object graph. Allocates nothing until the first issue.
/// </summary>
/// <remarks>
/// Generated validators pass one collector by reference through every nested validator, so a graph produces one result.
/// </remarks>
[EditorBrowsable(EditorBrowsableState.Never)]
public struct ErrorCollector
{
    private const int InitialCapacity = 16;
    private const int MaxCachedCapacity = 64;
    private const int AsyncClosedBit = unchecked((int)0x80000000);
    private const int AsyncCountMask = 0x7FFFFFFF;

    [ThreadStatic]
    private static ScratchBuffer? t_scratch;

    private ScratchBuffer? _buffer;
    private int _count;
    private int _errorCount;
    private int _asyncState;
    private int _generation;

    /// <summary>
    /// Gets the number of issues collected, of every severity.
    /// </summary>
    public readonly int Count => _count;

    /// <summary>
    /// Gets the number of issues of <see cref="Severity.Error"/> collected.
    /// </summary>
    public readonly int ErrorCount => _errorCount;

    /// <summary>
    /// Adds an issue.
    /// </summary>
    /// <param name="path">The location of the issue.</param>
    /// <param name="rule">The descriptor of the rule that produced the issue.</param>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public void Add(string path, RuleDescriptor rule)
    {
        ScratchBuffer? buffer = _buffer;
        int count = _count;
        if (buffer is not null && (uint)count < (uint)buffer.ActiveCapacity)
        {
            Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(buffer.Items), count) = new ValidationError(path, rule);
            _count = count + 1;
            if (rule.Severity == Severity.Error)
            {
                _errorCount++;
            }

            return;
        }

        AddSlow(new ValidationError(path, rule));
    }

    /// <summary>
    /// Adds an issue that captures the failing value.
    /// </summary>
    /// <param name="path">The location of the issue.</param>
    /// <param name="rule">The descriptor of the rule that produced the issue.</param>
    /// <param name="attemptedValue">The failing value.</param>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public void Add(string path, RuleDescriptor rule, object? attemptedValue)
    {
        ScratchBuffer? buffer = _buffer;
        int count = _count;
        if (buffer is not null && (uint)count < (uint)buffer.ActiveCapacity)
        {
            Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(buffer.Items), count) = new ValidationError(path, rule, attemptedValue);
            _count = count + 1;
            if (rule.Severity == Severity.Error)
            {
                _errorCount++;
            }

            return;
        }

        AddSlow(new ValidationError(path, rule, attemptedValue));
    }

    /// <summary>
    /// Gets a value indicating whether async rules run: no rule other than an async rule has produced an issue of
    /// <see cref="Severity.Error"/> so far.
    /// </summary>
    /// <remarks>
    /// Async rules are skipped for input that is already invalid, so invalid input causes no I/O (ADR 0018).
    /// </remarks>
    public readonly bool AsyncRulesAllowed => _errorCount == _asyncState;

    /// <summary>
    /// Adds an issue produced by an async rule. Unlike <see cref="Add(string, RuleDescriptor)"/>, it doesn't stop later async rules.
    /// </summary>
    /// <param name="path">The location of the issue.</param>
    /// <param name="rule">The descriptor of the rule that produced the issue.</param>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public void AddAsyncFailure(string path, RuleDescriptor rule) => AddAsync(new ValidationError(path, rule));

    /// <summary>
    /// Adds an issue produced by an async rule that captures the failing value.
    /// </summary>
    /// <param name="path">The location of the issue.</param>
    /// <param name="rule">The descriptor of the rule that produced the issue.</param>
    /// <param name="attemptedValue">The failing value.</param>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public void AddAsyncFailure(string path, RuleDescriptor rule, object? attemptedValue) => AddAsync(new ValidationError(path, rule, attemptedValue));

    /// <summary>
    /// Creates an empty collector for work that runs alongside this one, such as a rule chain in a parallel block.
    /// </summary>
    /// <returns>An empty collector whose async rules run only if they would run in this collector.</returns>
    public readonly ErrorCollector Fork() => new() { _asyncState = AsyncRulesAllowed ? 0 : AsyncClosedBit };

    /// <summary>
    /// Appends the issues of a forked collector, after the issues of this one.
    /// </summary>
    /// <param name="other">The collector whose issues to append.</param>
    public void Append(in ErrorCollector other)
    {
        int otherCount = other._count;
        if (otherCount == 0)
        {
            return;
        }

        ReadOnlySpan<ValidationError> source = other._buffer!.Finalized is { } finalized && other._buffer.Generation == other._generation
            ? finalized.All
            : other._buffer.Items.AsSpan(0, otherCount);

        ScratchBuffer buffer = EnsureWritable(_count + otherCount);
        source.CopyTo(buffer.Items.AsSpan(_count));
        _count += otherCount;
        _errorCount += other._errorCount;
        _asyncState += other._asyncState & AsyncCountMask;
    }

    /// <summary>
    /// Prepends <paramref name="segment"/> to the paths of the issues added since <paramref name="start"/>.
    /// </summary>
    /// <param name="start">The value of <see cref="Count"/> before the nested validation ran.</param>
    /// <param name="segment">The path of the nested value, such as <c>Address</c>.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void PrefixPaths(int start, string segment)
    {
        if (start < _count)
        {
            PrefixPathsCore(start, segment);
        }
    }

    /// <summary>
    /// Prepends an indexed segment, such as <c>Lines[2]</c>, to the paths of the issues added since <paramref name="start"/>.
    /// </summary>
    /// <param name="start">The value of <see cref="Count"/> before the nested validation ran.</param>
    /// <param name="collection">The path of the collection, such as <c>Lines</c>.</param>
    /// <param name="index">The index of the element.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void PrefixPaths(int start, string collection, int index)
    {
        if (start < _count)
        {
            PrefixPathsCore(start, collection, index);
        }
    }

    /// <summary>
    /// Creates a result from a bitmask of failed rules and their prebuilt error templates.
    /// </summary>
    /// <param name="mask">The bitmask of failed rule indices.</param>
    /// <param name="templates">The prebuilt error for each rule index.</param>
    /// <returns>The result containing the issues indicated by <paramref name="mask"/>.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static ValidationResult FromBitmask(ulong mask, ValidationError[] templates)
    {
        ArgumentNullException.ThrowIfNull(templates);
        if (mask == 0UL)
        {
            return default;
        }

        if ((mask & (mask - 1UL)) == 0UL)
        {
            int bit = BitOperations.TrailingZeroCount(mask);
            if ((uint)bit >= (uint)templates.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(mask));
            }

            ref ValidationError single = ref Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(templates), bit);
            return single.Rule.Severity == Severity.Error
                ? new ValidationResult(single.Rule.GetOrCreateSingleInvalid(in single))
                : new ValidationResult(single.Rule.GetOrCreateSingleWarning(in single));
        }

        if ((uint)BitOperations.Log2(mask) >= (uint)templates.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(mask));
        }

        ref ValidationError src = ref MemoryMarshal.GetArrayDataReference(templates);

        int count = BitOperations.PopCount(mask);
        var errors = new ValidationError[count];
        ref ValidationError dst = ref MemoryMarshal.GetArrayDataReference(errors);
        bool hasError = false;
        do
        {
            int bit = BitOperations.TrailingZeroCount(mask);
            mask &= mask - 1UL;
            ref ValidationError item = ref Unsafe.Add(ref src, bit);
            if (!hasError && item.Rule.Severity == Severity.Error)
            {
                hasError = true;
            }

            dst = item;
            dst = ref Unsafe.Add(ref dst, 1);
        }
        while (mask != 0UL);

        return hasError
            ? new ValidationResult(new Invalid(errors))
            : new ValidationResult(new WarningIssues(errors));
    }

    /// <summary>
    /// Creates the result of the validation.
    /// </summary>
    /// <returns>A result that holds the collected issues; without issues, a result that allocates nothing.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public readonly ValidationResult ToResult() => _count == 0 ? default : FinalizeResult();

    [MethodImpl(MethodImplOptions.NoInlining)]
    private readonly ValidationResult FinalizeResult()
    {
        ScratchBuffer buffer = _buffer!;
        if (buffer.Finalized is { } existing && buffer.Generation == _generation)
        {
            return new ValidationResult(existing);
        }

        ValidationError[] items = buffer.Items;
        Issues result;
        int count = _count;
        if (count == 1)
        {
            ref ValidationError firstRef = ref MemoryMarshal.GetArrayDataReference(items);
            ValidationError first = firstRef;
            firstRef = default;
            if (_errorCount > 0)
            {
                result = first.AttemptedValue is null
                    ? first.Rule.GetOrCreateSingleInvalid(in first)
                    : new Invalid([first]);
            }
            else
            {
                result = first.AttemptedValue is null
                    ? first.Rule.GetOrCreateSingleWarning(in first)
                    : new WarningIssues([first]);
            }
        }
        else
        {
            var exact = new ValidationError[count];
            Span<ValidationError> source = MemoryMarshal.CreateSpan(ref MemoryMarshal.GetArrayDataReference(items), count);
            source.CopyTo(MemoryMarshal.CreateSpan(ref MemoryMarshal.GetArrayDataReference(exact), count));
            source.Clear();
            result = _errorCount > 0
                ? new Invalid(exact)
                : new WarningIssues(exact);
        }

        buffer.Finalized = result;
        buffer.ActiveCapacity = 0;
        if (items.Length <= MaxCachedCapacity)
        {
            ref ScratchBuffer? slot = ref t_scratch;
            if (slot is null)
            {
                slot = buffer;
            }
        }

        return new ValidationResult(result);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private void PrefixPathsCore(int start, string segment)
    {
        ScratchBuffer buffer = EnsureWritable(_count);
        ref ValidationError head = ref MemoryMarshal.GetArrayDataReference(buffer.Items);
        for (int i = start; i < _count; i++)
        {
            ref ValidationError slot = ref Unsafe.Add(ref head, i);
            ValidationError e = slot;
            slot = new ValidationError(e.Rule.CombinePath(segment, e.Path), e.Rule, e.AttemptedValue);
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private void PrefixPathsCore(int start, string collection, int index)
    {
        ScratchBuffer buffer = EnsureWritable(_count);
        ref ValidationError head = ref MemoryMarshal.GetArrayDataReference(buffer.Items);
        for (int i = start; i < _count; i++)
        {
            ref ValidationError slot = ref Unsafe.Add(ref head, i);
            ValidationError e = slot;
            slot = new ValidationError(e.Rule.IndexPath(collection, index, e.Path), e.Rule, e.AttemptedValue);
        }
    }

    private void AddSlow(in ValidationError error)
    {
        ScratchBuffer buffer = EnsureWritable(_count + 1);
        Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(buffer.Items), _count++) = error;
        if (error.Rule.Severity == Severity.Error)
        {
            _errorCount++;
        }
    }

    private void AddAsync(in ValidationError error)
    {
        AddSlow(in error);
        if (error.Rule.Severity == Severity.Error)
        {
            _asyncState++;
        }
    }

    private ScratchBuffer EnsureWritable(int required)
    {
        ScratchBuffer? buffer = _buffer;
        if (buffer is null)
        {
            ref ScratchBuffer? slot = ref t_scratch;
            buffer = slot;
            if (buffer is not null)
            {
                slot = null;
                buffer.Finalized = null;
                buffer.ActiveCapacity = buffer.Items.Length;
            }
            else
            {
                buffer = new ScratchBuffer();
            }

            _generation = ++buffer.Generation;
            _buffer = buffer;
        }
        else if (buffer.Finalized is not null)
        {
            ReadOnlySpan<ValidationError> previous = buffer.Finalized.All;
            buffer = new ScratchBuffer(Math.Max(InitialCapacity, required));
            previous.CopyTo(buffer.Items);
            _generation = ++buffer.Generation;
            _buffer = buffer;
        }

        if (required > buffer.Items.Length)
        {
            int nextCapacity = buffer.Items.Length * 2;
            while (nextCapacity < required)
            {
                nextCapacity *= 2;
            }

            Array.Resize(ref buffer.Items, nextCapacity);
            buffer.ActiveCapacity = nextCapacity;
        }

        return buffer;
    }

    private sealed class ScratchBuffer
    {
        internal ValidationError[] Items;
        internal int ActiveCapacity;
        internal Issues? Finalized;
        internal int Generation;

        internal ScratchBuffer()
        {
            Items = new ValidationError[InitialCapacity];
            ActiveCapacity = InitialCapacity;
        }

        internal ScratchBuffer(int capacity)
        {
            Items = new ValidationError[capacity];
            ActiveCapacity = capacity;
        }
    }
}
