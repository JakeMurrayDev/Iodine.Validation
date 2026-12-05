using System;

namespace Iodine.Validation;

/// <summary>
/// Represents a validation that produced no issue of <see cref="Severity.Error"/>.
/// </summary>
public readonly struct Valid
{
    private readonly Issues? _warnings;

    internal Valid(Issues? warnings) => _warnings = warnings;

    /// <summary>
    /// Gets the issues of <see cref="Severity.Warning"/> and <see cref="Severity.Info"/> the validation produced.
    /// </summary>
    public ReadOnlySpan<ValidationError> Warnings => _warnings is null ? default : _warnings.All;

    internal Issues? Issues => _warnings;
}
