namespace Iodine.Validation;

/// <summary>
/// Represents a named argument of a rule, such as the maximum of <c>MaximumLength</c>, that message templates can name.
/// </summary>
public readonly struct RuleArg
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
}
