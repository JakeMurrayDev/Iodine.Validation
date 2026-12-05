using System;

namespace Iodine.Validation;

/// <summary>
/// Describes one rule call site: its code, names, message template, arguments and severity.
/// </summary>
/// <remarks>
/// Generated validators create one descriptor per rule call site when the validator type is initialized.
/// Errors reference the descriptor, so validation formats no messages.
/// </remarks>
public sealed class RuleDescriptor
{
    private readonly string[] _localizationKeys;
    private readonly RuleArg[] _args;

    /// <summary>
    /// Initializes a new instance of the <see cref="RuleDescriptor"/> class.
    /// </summary>
    /// <param name="code">The error code, such as <c>NotEmpty</c>.</param>
    /// <param name="displayName">The display name that messages use for the validated member.</param>
    /// <param name="propertyName">The C# member path of the validated member, or an empty string for an object-level rule.</param>
    /// <param name="defaultTemplate">The message template used when no formatter supplies one.</param>
    /// <param name="severity">The severity of the issues the rule produces.</param>
    /// <param name="localizationKeys">The localization keys to try, most specific first.</param>
    /// <param name="args">The named rule arguments.</param>
    /// <param name="comparisonName">The display name of the other member of a cross-property rule, or <see langword="null"/>.</param>
    public RuleDescriptor(
        string code,
        string displayName,
        string propertyName,
        string defaultTemplate,
        Severity severity,
        string[] localizationKeys,
        RuleArg[] args,
        string? comparisonName = null)
    {
        ArgumentNullException.ThrowIfNull(code);
        ArgumentNullException.ThrowIfNull(displayName);
        ArgumentNullException.ThrowIfNull(propertyName);
        ArgumentNullException.ThrowIfNull(defaultTemplate);
        ArgumentNullException.ThrowIfNull(localizationKeys);
        ArgumentNullException.ThrowIfNull(args);

        Code = code;
        DisplayName = displayName;
        PropertyName = propertyName;
        DefaultTemplate = defaultTemplate;
        Severity = severity;
        _localizationKeys = localizationKeys;
        _args = args;
        ComparisonName = comparisonName;
    }

    /// <summary>
    /// Gets the error code, such as <c>NotEmpty</c>.
    /// </summary>
    public string Code { get; }

    /// <summary>
    /// Gets the display name that messages use for the validated member.
    /// </summary>
    public string DisplayName { get; }

    /// <summary>
    /// Gets the C# member path of the validated member, or an empty string for an object-level rule.
    /// </summary>
    public string PropertyName { get; }

    /// <summary>
    /// Gets the message template used when no formatter supplies one.
    /// </summary>
    public string DefaultTemplate { get; }

    /// <summary>
    /// Gets the severity of the issues the rule produces.
    /// </summary>
    public Severity Severity { get; }

    /// <summary>
    /// Gets the most specific localization key, such as <c>CreateUser_Email_NotEmpty_Error</c>.
    /// </summary>
    public string LocalizationKey => _localizationKeys.Length == 0 ? Code + "_Error" : _localizationKeys[0];

    /// <summary>
    /// Gets the localization keys to try, most specific first.
    /// </summary>
    public ReadOnlySpan<string> LocalizationKeys => _localizationKeys;

    /// <summary>
    /// Gets the named rule arguments.
    /// </summary>
    public ReadOnlySpan<RuleArg> Args => _args;

    /// <summary>
    /// Gets the display name of the other member of a cross-property rule, or <see langword="null"/>.
    /// </summary>
    public string? ComparisonName { get; }
}
