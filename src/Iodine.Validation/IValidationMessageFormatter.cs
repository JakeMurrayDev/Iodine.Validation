using System.Globalization;

namespace Iodine.Validation;

/// <summary>
/// Supplies message templates for rules, for example from localized resources.
/// </summary>
/// <remarks>
/// An implementation tries <see cref="RuleDescriptor.LocalizationKeys"/>, most specific first, and returns the first template it has.
/// Templates name placeholders in braces, such as <c>{DisplayName}</c> or <c>{MaxLength}</c>; see <see cref="ValidationError.FormatMessage"/>.
/// </remarks>
public interface IValidationMessageFormatter
{
    /// <summary>
    /// Gets the message template for <paramref name="rule"/> in <paramref name="culture"/>.
    /// </summary>
    /// <param name="rule">The descriptor of the rule that produced the issue.</param>
    /// <param name="culture">The culture of the message.</param>
    /// <returns>The template, or <see langword="null"/> to use <see cref="RuleDescriptor.DefaultTemplate"/>.</returns>
    string? GetTemplate(RuleDescriptor rule, CultureInfo culture);
}
