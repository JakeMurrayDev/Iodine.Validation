using System;
using System.Globalization;
using System.Runtime.CompilerServices;

namespace Iodine.Validation;

/// <summary>
/// Represents one validation issue: where it is, which rule produced it, and optionally the failing value.
/// </summary>
/// <remarks>
/// Two issues are equal when they have the same path (ordinal), the same rule descriptor instance, and attempted values
/// that are equal by <see cref="object.Equals(object, object)"/>. Comparing them allocates nothing.
/// </remarks>
public readonly struct ValidationError : IEquatable<ValidationError>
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
    /// <para>
    /// Unless the template reads <c>{PropertyValue}</c> of an attempted value, the message depends only on the rule, the
    /// template and the culture, so <see cref="Rule"/> keeps the last message formatted from it and returns it again,
    /// without allocating, for the same template (compared by value). A message whose values are all strings, such as
    /// <c>"{DisplayName} must not be empty."</c>, is reused for any culture; one that formats a number or another value type
    /// is reused for the same culture instance, and only when that culture is read-only (such as
    /// <see cref="CultureInfo.InvariantCulture"/> or one from <see cref="CultureInfo.GetCultureInfo(string)"/>), so the text
    /// can't go stale. A message that formats an argument of a reference type other than <see cref="string"/> is never reused.
    /// Each rule keeps one message: alternating templates or cultures replace it.
    /// </para>
    /// </remarks>
    public string FormatMessage(IValidationMessageFormatter? formatter = null, CultureInfo? culture = null)
    {
        RuleDescriptor rule = Rule ?? throw new InvalidOperationException("The error has no rule descriptor.");
        CultureInfo resolved = culture ?? CultureInfo.InvariantCulture;
        string template = formatter?.GetTemplate(rule, resolved) ?? rule.DefaultTemplate;
        return rule.FormatMessage(this, template, resolved);
    }

    /// <summary>
    /// Formats the message of the issue into a span of characters.
    /// </summary>
    /// <param name="destination">The span to write the message to.</param>
    /// <param name="charsWritten">When this method returns, the number of characters written to <paramref name="destination"/>.</param>
    /// <param name="formatter">The source of the message template, such as localized resources; <see langword="null"/> to use <see cref="RuleDescriptor.DefaultTemplate"/>.</param>
    /// <param name="culture">The culture used to look up the template and format argument values; <see langword="null"/> for the invariant culture.</param>
    /// <returns><see langword="true"/> if the whole message fit in <paramref name="destination"/>; otherwise, <see langword="false"/>.</returns>
    /// <remarks>
    /// Writes the same text as <see cref="FormatMessage"/>. Allocates nothing when every value in the message is a string or
    /// implements <see cref="ISpanFormattable"/>, including messages that read <c>{PropertyValue}</c>. It copies a message
    /// <see cref="FormatMessage"/> has cached, and caches none itself.
    /// </remarks>
    public bool TryFormatMessage(Span<char> destination, out int charsWritten, IValidationMessageFormatter? formatter = null, CultureInfo? culture = null)
    {
        RuleDescriptor rule = Rule ?? throw new InvalidOperationException("The error has no rule descriptor.");
        CultureInfo resolved = culture ?? CultureInfo.InvariantCulture;
        string template = formatter?.GetTemplate(rule, resolved) ?? rule.DefaultTemplate;
        if (rule.TryGetFormattedMessage(this, template, resolved, out string cached))
        {
            charsWritten = 0;
            return MessageTemplate.TryCopy(cached, destination, ref charsWritten);
        }

        return MessageTemplate.TryFormat(this, template, resolved, destination, out charsWritten);
    }

    /// <summary>
    /// Determines whether two issues are equal.
    /// </summary>
    /// <param name="left">The first issue.</param>
    /// <param name="right">The second issue.</param>
    /// <returns><see langword="true"/> if the issues have the same path, rule and attempted value; otherwise, <see langword="false"/>.</returns>
    public static bool operator ==(ValidationError left, ValidationError right) => left.Equals(right);

    /// <summary>
    /// Determines whether two issues are not equal.
    /// </summary>
    /// <param name="left">The first issue.</param>
    /// <param name="right">The second issue.</param>
    /// <returns><see langword="true"/> if the issues differ in path, rule or attempted value; otherwise, <see langword="false"/>.</returns>
    public static bool operator !=(ValidationError left, ValidationError right) => !left.Equals(right);

    /// <inheritdoc/>
    /// <remarks>
    /// Compares paths with ordinal comparison, rule descriptors by reference (one exists per rule call site, so this also
    /// covers code, severity and message), and attempted values with <see cref="object.Equals(object, object)"/>.
    /// </remarks>
    public bool Equals(ValidationError other) =>
        ReferenceEquals(Rule, other.Rule)
        && string.Equals(Path, other.Path, StringComparison.Ordinal)
        && Equals(AttemptedValue, other.AttemptedValue);

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is ValidationError other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode() =>
        HashCode.Combine(Path, Rule is null ? 0 : RuntimeHelpers.GetHashCode(Rule), AttemptedValue);
}
