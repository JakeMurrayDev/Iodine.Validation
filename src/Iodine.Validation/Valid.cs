using System;
using System.Runtime.CompilerServices;

namespace Iodine.Validation;

/// <summary>
/// Represents a validation that produced no issue of <see cref="Severity.Error"/>.
/// </summary>
/// <remarks>
/// Two outcomes are equal when both have no warnings, or both hold the same warnings instance. Comparing them allocates nothing.
/// </remarks>
public readonly struct Valid : IEquatable<Valid>
{
    private readonly Issues? _warnings;

    internal Valid(Issues? warnings) => _warnings = warnings;

    /// <summary>
    /// Gets the issues of <see cref="Severity.Warning"/> and <see cref="Severity.Info"/> the validation produced.
    /// </summary>
    public ReadOnlySpan<ValidationError> Warnings => _warnings is null ? default : _warnings.All;

    internal Issues? Issues => _warnings;

    /// <summary>
    /// Determines whether two outcomes are equal.
    /// </summary>
    /// <param name="left">The first outcome.</param>
    /// <param name="right">The second outcome.</param>
    /// <returns><see langword="true"/> if the outcomes hold the same warnings; otherwise, <see langword="false"/>.</returns>
    public static bool operator ==(Valid left, Valid right) => left.Equals(right);

    /// <summary>
    /// Determines whether two outcomes are not equal.
    /// </summary>
    /// <param name="left">The first outcome.</param>
    /// <param name="right">The second outcome.</param>
    /// <returns><see langword="true"/> if the outcomes hold different warnings; otherwise, <see langword="false"/>.</returns>
    public static bool operator !=(Valid left, Valid right) => !left.Equals(right);

    /// <inheritdoc/>
    /// <remarks>
    /// Outcomes are equal when both have no warnings, or both hold the same warnings instance. Warnings are compared by
    /// reference, not item by item, as <see cref="ValidationResult.Equals(ValidationResult)"/> compares issues. Allocates nothing.
    /// </remarks>
    public bool Equals(Valid other) => ReferenceEquals(_warnings, other._warnings);

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is Valid other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode() => _warnings is null ? 0 : RuntimeHelpers.GetHashCode(_warnings);
}
