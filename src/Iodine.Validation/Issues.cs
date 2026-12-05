using System;

namespace Iodine.Validation;

/// <summary>
/// Represents the issues a validation produced, in the order they were found.
/// </summary>
public abstract class Issues
{
    private readonly ValidationError[] _items;
    private readonly int _count;

    private protected Issues(ValidationError[] items, int count)
    {
        _items = items;
        _count = count;
    }

    /// <summary>
    /// Gets every issue, of every severity.
    /// </summary>
    public ReadOnlySpan<ValidationError> All => new(_items, 0, _count);
}

/// <summary>
/// Represents the issues of a validation that produced at least one issue of <see cref="Severity.Error"/>.
/// </summary>
public sealed class Invalid : Issues
{
    internal Invalid(ValidationError[] items, int count)
        : base(items, count)
    {
    }

    /// <summary>
    /// Gets every issue, of every severity.
    /// </summary>
    public ReadOnlySpan<ValidationError> Errors => All;
}

internal sealed class WarningIssues : Issues
{
    internal WarningIssues(ValidationError[] items, int count)
        : base(items, count)
    {
        BoxedValid = new Valid(this);
    }

    internal object BoxedValid { get; }
}
