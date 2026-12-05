using System;
using System.Globalization;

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

    /// <summary>
    /// Formats the message of the issue. Nothing is formatted until this method is called.
    /// </summary>
    /// <param name="formatter">The source of the message template, such as localized resources; <see langword="null"/> to use <see cref="RuleDescriptor.DefaultTemplate"/>.</param>
    /// <param name="culture">The culture used to look up the template and format argument values; <see langword="null"/> for the invariant culture.</param>
    /// <returns>The formatted message.</returns>
    /// <remarks>
    /// The template is the one <paramref name="formatter"/> supplies, or <see cref="RuleDescriptor.DefaultTemplate"/> when it supplies none.
    /// These placeholders are replaced: <c>{DisplayName}</c>, <c>{PropertyName}</c>, <c>{PropertyValue}</c> (only when
    /// <see cref="AttemptedValue"/> is not <see langword="null"/>), <c>{ComparisonName}</c> (only for cross-property rules), and
    /// each named rule argument, such as <c>{MaxLength}</c>. Values that implement <see cref="IFormattable"/> are formatted
    /// with <paramref name="culture"/>. Any other placeholder is kept verbatim.
    /// </remarks>
    public string FormatMessage(IValidationMessageFormatter? formatter = null, CultureInfo? culture = null)
    {
        RuleDescriptor rule = Rule ?? throw new InvalidOperationException("The error has no rule descriptor.");
        CultureInfo resolved = culture ?? CultureInfo.InvariantCulture;
        string template = formatter?.GetTemplate(rule, resolved) ?? rule.DefaultTemplate;
        return MessageTemplate.Format(this, template, resolved);
    }
}
