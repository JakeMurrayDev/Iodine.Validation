using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;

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
    private const int InitialCapacity = 4;

    private ValidationError[]? _items;
    private int _count;
    private int _errorCount;
    private int _asyncErrorCount;
    private bool _asyncRulesClosed;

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
    public void Add(string path, RuleDescriptor rule) => Add(new ValidationError(path, rule));

    /// <summary>
    /// Adds an issue that captures the failing value.
    /// </summary>
    /// <param name="path">The location of the issue.</param>
    /// <param name="rule">The descriptor of the rule that produced the issue.</param>
    /// <param name="attemptedValue">The failing value.</param>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public void Add(string path, RuleDescriptor rule, object? attemptedValue) => Add(new ValidationError(path, rule, attemptedValue));

    /// <summary>
    /// Gets a value indicating whether async rules run: no rule other than an async rule has produced an issue of
    /// <see cref="Severity.Error"/> so far.
    /// </summary>
    /// <remarks>
    /// Async rules are skipped for input that is already invalid, so invalid input causes no I/O (ADR 0018).
    /// </remarks>
    public readonly bool AsyncRulesAllowed => !_asyncRulesClosed && _errorCount == _asyncErrorCount;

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
    public readonly ErrorCollector Fork() => new() { _asyncRulesClosed = !AsyncRulesAllowed };

    /// <summary>
    /// Appends the issues of a forked collector, after the issues of this one.
    /// </summary>
    /// <param name="other">The collector whose issues to append.</param>
    public void Append(in ErrorCollector other)
    {
        for (int i = 0; i < other._count; i++)
        {
            Add(in other._items![i]);
        }

        _asyncErrorCount += other._asyncErrorCount;
    }

    /// <summary>
    /// Prepends <paramref name="segment"/> to the paths of the issues added since <paramref name="start"/>.
    /// </summary>
    /// <param name="start">The value of <see cref="Count"/> before the nested validation ran.</param>
    /// <param name="segment">The path of the nested value, such as <c>Address</c>.</param>
    public void PrefixPaths(int start, string segment)
    {
        for (int i = start; i < _count; i++)
        {
            ValidationError e = _items![i];
            _items[i] = new ValidationError(ValidationPath.Combine(segment, e.Path), e.Rule, e.AttemptedValue);
        }
    }

    /// <summary>
    /// Prepends an indexed segment, such as <c>Lines[2]</c>, to the paths of the issues added since <paramref name="start"/>.
    /// </summary>
    /// <param name="start">The value of <see cref="Count"/> before the nested validation ran.</param>
    /// <param name="collection">The path of the collection, such as <c>Lines</c>.</param>
    /// <param name="index">The index of the element.</param>
    public void PrefixPaths(int start, string collection, int index)
    {
        for (int i = start; i < _count; i++)
        {
            ValidationError e = _items![i];
            _items[i] = new ValidationError(ValidationPath.Index(collection, index, e.Path), e.Rule, e.AttemptedValue);
        }
    }

    /// <summary>
    /// Creates the result of the validation.
    /// </summary>
    /// <returns>A result that holds the collected issues; without issues, a result that allocates nothing.</returns>
    public readonly ValidationResult ToResult()
    {
        if (_count == 0)
        {
            return default;
        }

        return _errorCount > 0
            ? new ValidationResult(new Invalid(_items!, _count))
            : new ValidationResult(new WarningIssues(_items!, _count));
    }

    private void Add(in ValidationError error)
    {
        if (_items is null)
        {
            _items = new ValidationError[InitialCapacity];
        }
        else if (_count == _items.Length)
        {
            Array.Resize(ref _items, _items.Length * 2);
        }

        _items[_count++] = error;
        if (error.Rule.Severity == Severity.Error)
        {
            _errorCount++;
        }
    }

    private void AddAsync(in ValidationError error)
    {
        Add(in error);
        if (error.Rule.Severity == Severity.Error)
        {
            _asyncErrorCount++;
        }
    }
}
