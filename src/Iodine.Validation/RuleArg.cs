using System;

namespace Iodine.Validation;

/// <summary>
/// Represents a named argument of a rule, such as the maximum of <c>MaximumLength</c>, that message templates can name.
/// </summary>
/// <remarks>
/// Two arguments are equal when their names are equal (ordinal) and their values are equal by <see cref="object.Equals(object, object)"/>.
/// </remarks>
public readonly struct RuleArg : IEquatable<RuleArg>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="RuleArg"/> structure.
    /// </summary>
    /// <param name="name">The placeholder name, such as <c>MaxLength</c>.</param>
    /// <param name="value">The argument value, read once when the descriptor is created.</param>
    public RuleArg(string name, object? value)
    {
        Name = name;
        Value = value;
    }

    /// <summary>
    /// Gets the placeholder name, such as <c>MaxLength</c>.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Gets the argument value. For a cross-property argument, this is the display name of the other member.
    /// </summary>
    public object? Value { get; }

    /// <summary>
    /// Determines whether two arguments are equal.
    /// </summary>
    /// <param name="left">The first argument.</param>
    /// <param name="right">The second argument.</param>
    /// <returns><see langword="true"/> if the arguments have the same name and equal values; otherwise, <see langword="false"/>.</returns>
    public static bool operator ==(RuleArg left, RuleArg right) => left.Equals(right);

    /// <summary>
    /// Determines whether two arguments are not equal.
    /// </summary>
    /// <param name="left">The first argument.</param>
    /// <param name="right">The second argument.</param>
    /// <returns><see langword="true"/> if the arguments differ in name or value; otherwise, <see langword="false"/>.</returns>
    public static bool operator !=(RuleArg left, RuleArg right) => !left.Equals(right);

    /// <inheritdoc/>
    /// <remarks>Compares names with ordinal comparison and values with <see cref="object.Equals(object, object)"/>.</remarks>
    public bool Equals(RuleArg other) =>
        string.Equals(Name, other.Name, StringComparison.Ordinal) && Equals(Value, other.Value);

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is RuleArg other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(Name, Value);
}
