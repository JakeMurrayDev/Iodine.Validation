namespace Iodine.Validation;

/// <summary>
/// Represents one validation issue: where it is, which rule produced it, and optionally the failing value.
/// </summary>
public readonly struct ValidationError
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ValidationError"/> structure.
    /// </summary>
    /// <param name="path">The location of the issue, such as <c>Lines[2].Sku</c>; an empty string for the root.</param>
    /// <param name="rule">The descriptor of the rule that produced the issue.</param>
    /// <param name="attemptedValue">The failing value when attempted values are captured; otherwise, <see langword="null"/>.</param>
    public ValidationError(string path, RuleDescriptor rule, object? attemptedValue = null)
    {
        Path = path;
        Rule = rule;
        AttemptedValue = attemptedValue;
    }

    /// <summary>
    /// Gets the location of the issue, such as <c>Lines[2].Sku</c>; an empty string for the root.
    /// </summary>
    public string Path { get; }

    /// <summary>
    /// Gets the descriptor of the rule that produced the issue.
    /// </summary>
    public RuleDescriptor Rule { get; }

    /// <summary>
    /// Gets the failing value when attempted values are captured; otherwise, <see langword="null"/>.
    /// </summary>
    public object? AttemptedValue { get; }

    /// <summary>
    /// Gets the severity of the issue.
    /// </summary>
    public Severity Severity => Rule.Severity;

    /// <summary>
    /// Gets the error code of the issue.
    /// </summary>
    public string Code => Rule.Code;
}
