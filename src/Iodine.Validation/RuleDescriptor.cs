using System;
using System.Globalization;
using System.Threading;

namespace Iodine.Validation;

/// <summary>
/// Describes one rule call site: its code, names, message template, arguments and severity.
/// </summary>
/// <remarks>
/// Generated validators create one descriptor per rule call site when the validator type is initialized.
/// Errors reference the descriptor, so validation formats no messages.
/// The descriptor keeps the last message formatted from it, keyed by template and culture, so formatting the same message
/// again allocates nothing; see <see cref="ValidationError.FormatMessage"/>.
/// </remarks>
public sealed class RuleDescriptor
{
    private const int IndexedCacheSize = 32;

    private readonly string[] _localizationKeys;
    private readonly RuleArg[] _args;
    private Invalid? _singleInvalid;
    private WarningIssues? _singleWarning;
    private PrefixedPathCache? _prefixedPath0;
    private PrefixedPathCache? _prefixedPath1;
    private IndexedPathCache? _indexedPath;
    private FormattedMessage? _message;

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

    internal string FormatMessage(in ValidationError error, string template, CultureInfo culture)
    {
        if (TryGetFormattedMessage(error, template, culture, out string cached))
        {
            return cached;
        }

        string message = MessageTemplate.Format(error, template, culture, out MessageDependency dependency);
        if (dependency == MessageDependency.None || (dependency == MessageDependency.Culture && culture.IsReadOnly))
        {
            Volatile.Write(
                ref _message,
                new FormattedMessage(template, dependency == MessageDependency.None ? null : culture, MessageTemplate.ReadsAttemptedValue(template), message));
        }

        return message;
    }

    internal bool TryGetFormattedMessage(in ValidationError error, string template, CultureInfo culture, out string message)
    {
        if (!MessageTemplate.HasPlaceholders(template))
        {
            message = template;
            return true;
        }

        FormattedMessage? cached = Volatile.Read(ref _message);
        if (cached is not null
            && (cached.Culture is null || ReferenceEquals(cached.Culture, culture))
            && (error.AttemptedValue is null || !cached.ReadsAttemptedValue)
            && (ReferenceEquals(cached.Template, template) || string.Equals(cached.Template, template, StringComparison.Ordinal)))
        {
            message = cached.Message;
            return true;
        }

        message = string.Empty;
        return false;
    }

    internal Invalid GetOrCreateSingleInvalid(in ValidationError error)
    {
        Invalid? cached = Volatile.Read(ref _singleInvalid);
        if (cached is not null && ReferenceEquals(cached.SinglePath, error.Path))
        {
            return cached;
        }

        var created = new Invalid([error]);
        if (cached is null)
        {
            Interlocked.CompareExchange(ref _singleInvalid, created, null);
        }

        return created;
    }

    internal WarningIssues GetOrCreateSingleWarning(in ValidationError error)
    {
        WarningIssues? cached = Volatile.Read(ref _singleWarning);
        if (cached is not null && ReferenceEquals(cached.SinglePath, error.Path))
        {
            return cached;
        }

        var created = new WarningIssues([error]);
        if (cached is null)
        {
            Interlocked.CompareExchange(ref _singleWarning, created, null);
        }

        return created;
    }

    internal string CombinePath(string segment, string child)
    {
        PrefixedPathCache? first = Volatile.Read(ref _prefixedPath0);
        if (first is not null
            && ReferenceEquals(first.Segment, segment)
            && ReferenceEquals(first.Child, child))
        {
            return first.Combined;
        }

        PrefixedPathCache? second = Volatile.Read(ref _prefixedPath1);
        if (second is not null
            && ReferenceEquals(second.Segment, segment)
            && ReferenceEquals(second.Child, child))
        {
            return second.Combined;
        }

        string combined = ValidationPath.Combine(segment, child);
        if (first is null)
        {
            Interlocked.CompareExchange(ref _prefixedPath0, new PrefixedPathCache(segment, child, combined), null);
        }
        else if (second is null)
        {
            Interlocked.CompareExchange(ref _prefixedPath1, new PrefixedPathCache(segment, child, combined), null);
        }

        return combined;
    }

    internal string IndexPath(string collection, int index, string child)
    {
        if ((uint)index < IndexedCacheSize)
        {
            IndexedPathCache? cache = Volatile.Read(ref _indexedPath);
            if (cache is null)
            {
                var created = new IndexedPathCache(collection, child);
                cache = Interlocked.CompareExchange(ref _indexedPath, created, null) ?? created;
            }

            if (ReferenceEquals(cache.Collection, collection) && ReferenceEquals(cache.Child, child))
            {
                string?[] paths = cache.Paths;
                string? existing = Volatile.Read(ref paths[index]);
                if (existing is not null)
                {
                    return existing;
                }

                string formatted = ValidationPath.Index(collection, index, child);
                Volatile.Write(ref paths[index], formatted);
                return formatted;
            }
        }

        return ValidationPath.Index(collection, index, child);
    }

    private sealed class FormattedMessage(string template, CultureInfo? culture, bool readsAttemptedValue, string message)
    {
        internal readonly string Template = template;
        internal readonly CultureInfo? Culture = culture;
        internal readonly bool ReadsAttemptedValue = readsAttemptedValue;
        internal readonly string Message = message;
    }

    private sealed class PrefixedPathCache(string segment, string child, string combined)
    {
        internal readonly string Segment = segment;
        internal readonly string Child = child;
        internal readonly string Combined = combined;
    }

    private sealed class IndexedPathCache(string collection, string child)
    {
        internal readonly string Collection = collection;
        internal readonly string Child = child;
        internal readonly string?[] Paths = new string?[IndexedCacheSize];
    }
}
