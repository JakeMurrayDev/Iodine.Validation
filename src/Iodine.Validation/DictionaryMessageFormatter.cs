using System;
using System.Collections.Generic;
using System.Globalization;

namespace Iodine.Validation;

/// <summary>
/// Supplies message templates from a dictionary keyed by localization key, such as <c>NotEmpty_Error</c>.
/// </summary>
/// <remarks>
/// Useful for tests and for applications with a single language: the culture is ignored.
/// Keys are tried in the order of <see cref="RuleDescriptor.LocalizationKeys"/>, most specific first;
/// a rule without localization keys is looked up by <see cref="RuleDescriptor.LocalizationKey"/>.
/// </remarks>
public sealed class DictionaryMessageFormatter : IValidationMessageFormatter
{
    private readonly IReadOnlyDictionary<string, string> _templates;

    /// <summary>
    /// Initializes a new instance of the <see cref="DictionaryMessageFormatter"/> class.
    /// </summary>
    /// <param name="templates">The message templates, keyed by localization key.</param>
    public DictionaryMessageFormatter(IReadOnlyDictionary<string, string> templates)
    {
        ArgumentNullException.ThrowIfNull(templates);
        _templates = templates;
    }

    /// <inheritdoc/>
    public string? GetTemplate(RuleDescriptor rule, CultureInfo culture)
    {
        ArgumentNullException.ThrowIfNull(rule);

        ReadOnlySpan<string> keys = rule.LocalizationKeys;
        if (keys.IsEmpty)
        {
            return _templates.TryGetValue(rule.LocalizationKey, out string? fallback) ? fallback : null;
        }

        foreach (string key in keys)
        {
            if (_templates.TryGetValue(key, out string? template))
            {
                return template;
            }
        }

        return null;
    }
}
