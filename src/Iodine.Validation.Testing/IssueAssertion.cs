using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Iodine.Validation.Testing;

/// <summary>
/// Represents the issues that matched an assertion such as
/// <see cref="ValidationResultAssertions.ShouldHaveError(ValidationResult, string, string?)"/>, which further conditions can narrow.
/// </summary>
/// <remarks>
/// Each condition keeps only the matching issues that satisfy it, and throws <see cref="ValidationAssertionException"/> when none do.
/// So <c>result.ShouldHaveError("Email").WithCode("NotEmpty").WithMessage("Email is required.")</c> passes when one issue
/// satisfies every condition.
/// </remarks>
public sealed class IssueAssertion
{
    private readonly ValidationError[] _all;
    private ValidationError[] _matches;
    private string _criteria;

    internal IssueAssertion(ValidationResult result, ValidationError[] all, ValidationError[] matches, string criteria)
    {
        And = result;
        _all = all;
        _matches = matches;
        _criteria = criteria;
    }

    /// <summary>
    /// Gets the result the assertion was made on, so further assertions can follow.
    /// </summary>
    public ValidationResult And { get; }

    /// <summary>
    /// Gets the issues that satisfy every condition so far, in the order they were found.
    /// </summary>
    public IReadOnlyList<ValidationError> Matches => _matches;

    /// <summary>
    /// Keeps the matching issues with the error code <paramref name="code"/>.
    /// </summary>
    /// <param name="code">The error code, such as <c>NotEmpty</c>.</param>
    /// <returns>This instance, so further conditions can follow.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="code"/> is <see langword="null"/>.</exception>
    /// <exception cref="ValidationAssertionException">No matching issue has the code.</exception>
    public IssueAssertion WithCode(string code)
    {
        ArgumentNullException.ThrowIfNull(code);
        return Narrow(
            "with code " + IssueText.Quote(code),
            "a different code",
            static (in ValidationError issue, object? state) => string.Equals(issue.Code, (string)state!, StringComparison.Ordinal),
            code);
    }

    /// <summary>
    /// Keeps the matching issues of severity <paramref name="severity"/>.
    /// </summary>
    /// <param name="severity">The severity.</param>
    /// <returns>This instance, so further conditions can follow.</returns>
    /// <exception cref="ValidationAssertionException">No matching issue has the severity.</exception>
    public IssueAssertion WithSeverity(Severity severity) => Narrow(
        "with severity " + severity.ToString(),
        "a different severity",
        static (in ValidationError issue, object? state) => issue.Severity == (Severity)state!,
        severity);

    /// <summary>
    /// Keeps the matching issues whose formatted message is <paramref name="expected"/>.
    /// </summary>
    /// <param name="expected">The whole expected message, compared ordinally.</param>
    /// <param name="formatter">The source of message templates; <see langword="null"/> to use each rule's default template.</param>
    /// <param name="culture">The culture of the messages; <see langword="null"/> for the invariant culture.</param>
    /// <returns>This instance, so further conditions can follow.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="expected"/> is <see langword="null"/>.</exception>
    /// <exception cref="ValidationAssertionException">No matching issue has the message.</exception>
    public IssueAssertion WithMessage(string expected, IValidationMessageFormatter? formatter = null, CultureInfo? culture = null)
    {
        ArgumentNullException.ThrowIfNull(expected);
        return NarrowByMessage("with message " + IssueText.Quote(expected), expected, false, formatter, culture);
    }

    /// <summary>
    /// Keeps the matching issues whose formatted message contains <paramref name="expected"/>.
    /// </summary>
    /// <param name="expected">The text the message must contain, compared ordinally.</param>
    /// <param name="formatter">The source of message templates; <see langword="null"/> to use each rule's default template.</param>
    /// <param name="culture">The culture of the messages; <see langword="null"/> for the invariant culture.</param>
    /// <returns>This instance, so further conditions can follow.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="expected"/> is <see langword="null"/>.</exception>
    /// <exception cref="ValidationAssertionException">No matching issue has a message that contains the text.</exception>
    public IssueAssertion WithMessageContaining(string expected, IValidationMessageFormatter? formatter = null, CultureInfo? culture = null)
    {
        ArgumentNullException.ThrowIfNull(expected);
        return NarrowByMessage("with a message containing " + IssueText.Quote(expected), expected, true, formatter, culture);
    }

    /// <summary>
    /// Keeps the matching issues whose attempted value equals <paramref name="expected"/>.
    /// </summary>
    /// <param name="expected">The expected value, compared with <see cref="object.Equals(object?, object?)"/>.</param>
    /// <returns>This instance, so further conditions can follow.</returns>
    /// <exception cref="ValidationAssertionException">No matching issue has the attempted value.</exception>
    /// <remarks>
    /// An issue has an attempted value only when the rule captures it, such as with <c>IncludeValue()</c>; otherwise its attempted value is <see langword="null"/>.
    /// </remarks>
    public IssueAssertion WithAttemptedValue(object? expected) => Narrow(
        "with attempted value " + IssueText.Value(expected),
        "a different attempted value",
        static (in ValidationError issue, object? state) => Equals(issue.AttemptedValue, state),
        expected);

    /// <summary>
    /// Keeps the matching issues whose display name is <paramref name="displayName"/>.
    /// </summary>
    /// <param name="displayName">The display name, such as <c>Customer name</c>, compared ordinally.</param>
    /// <returns>This instance, so further conditions can follow.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="displayName"/> is <see langword="null"/>.</exception>
    /// <exception cref="ValidationAssertionException">No matching issue has the display name.</exception>
    public IssueAssertion WithDisplayName(string displayName)
    {
        ArgumentNullException.ThrowIfNull(displayName);
        return Narrow(
            "with display name " + IssueText.Quote(displayName),
            "a different display name",
            static (in ValidationError issue, object? state) => string.Equals(issue.Rule.DisplayName, (string)state!, StringComparison.Ordinal),
            displayName);
    }

    /// <summary>
    /// Keeps the matching issues whose rule has an argument named <paramref name="name"/> equal to <paramref name="value"/>.
    /// </summary>
    /// <param name="name">The argument name, such as <c>MaxLength</c>.</param>
    /// <param name="value">The expected value, compared with <see cref="object.Equals(object?, object?)"/>.</param>
    /// <returns>This instance, so further conditions can follow.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="name"/> is <see langword="null"/>.</exception>
    /// <exception cref="ValidationAssertionException">No matching issue has the argument.</exception>
    public IssueAssertion WithArgument(string name, object? value)
    {
        ArgumentNullException.ThrowIfNull(name);
        return Narrow(
            "with argument " + name + " = " + IssueText.Value(value),
            "different arguments",
            static (in ValidationError issue, object? state) =>
            {
                var expected = (RuleArg)state!;
                foreach (RuleArg arg in issue.Rule.Args)
                {
                    if (string.Equals(arg.Name, expected.Name, StringComparison.Ordinal) && Equals(arg.Value, expected.Value))
                    {
                        return true;
                    }
                }

                return false;
            },
            new RuleArg(name, value));
    }

    /// <summary>
    /// Asserts that exactly one issue satisfies every condition so far.
    /// </summary>
    /// <returns>The single matching issue.</returns>
    /// <exception cref="ValidationAssertionException">More than one issue matches.</exception>
    public ValidationError Single()
    {
        if (_matches.Length != 1)
        {
            var text = new StringBuilder();
            text.Append("Expected exactly one ").Append(_criteria).Append(", but found ").Append(_matches.Length.ToString(CultureInfo.InvariantCulture)).AppendLine(":");
            IssueText.AppendIssues(text, _matches);
            throw IssueText.Failure(text.ToString().TrimEnd(), _all);
        }

        return _matches[0];
    }

    /// <summary>
    /// Asserts that the result has no issues, of any severity, other than those that satisfy every condition so far.
    /// </summary>
    /// <returns>The result, so further assertions can follow.</returns>
    /// <exception cref="ValidationAssertionException">The result has another issue.</exception>
    public ValidationResult Only()
    {
        var others = new List<ValidationError>();
        foreach (ValidationError issue in _all)
        {
            if (!Contains(_matches, issue))
            {
                others.Add(issue);
            }
        }

        if (others.Count != 0)
        {
            var text = new StringBuilder();
            text.Append("Expected only ").Append(IssueText.Plural(_criteria)).Append(", but also found ").Append(IssueText.Count(others.Count, "other issue")).AppendLine(":");
            IssueText.AppendIssues(text, others);
            throw IssueText.Failure(text.ToString().TrimEnd(), _all);
        }

        return And;
    }

    private IssueAssertion NarrowByMessage(string condition, string expected, bool contains, IValidationMessageFormatter? formatter, CultureInfo? culture)
    {
        var kept = new List<ValidationError>();
        foreach (ValidationError issue in _matches)
        {
            string message = issue.FormatMessage(formatter, culture);
            if (contains ? message.Contains(expected, StringComparison.Ordinal) : string.Equals(message, expected, StringComparison.Ordinal))
            {
                kept.Add(issue);
            }
        }

        return Keep(condition, "a different message", kept, formatter, culture);
    }

    private IssueAssertion Narrow(string condition, string difference, IssuePredicate predicate, object? state)
    {
        var kept = new List<ValidationError>();
        foreach (ValidationError issue in _matches)
        {
            if (predicate(issue, state))
            {
                kept.Add(issue);
            }
        }

        return Keep(condition, difference, kept, null, null);
    }

    private IssueAssertion Keep(string condition, string difference, List<ValidationError> kept, IValidationMessageFormatter? formatter, CultureInfo? culture)
    {
        if (kept.Count == 0)
        {
            var text = new StringBuilder();
            text.Append("Expected ").Append(IssueText.WithArticle(_criteria)).Append(' ').Append(condition).Append(", but ")
                .Append(_matches.Length == 1 ? "the matching " + _criteria + " has" : "the " + _matches.Length.ToString(CultureInfo.InvariantCulture) + " matching issues have")
                .Append(' ').Append(difference).AppendLine(":");
            IssueText.AppendIssues(text, _matches, formatter, culture);
            throw IssueText.Failure(text.ToString().TrimEnd(), _all);
        }

        _matches = [.. kept];
        _criteria = _criteria + " " + condition;
        return this;
    }

    private static bool Contains(ValidationError[] issues, in ValidationError issue)
    {
        foreach (ValidationError candidate in issues)
        {
            if (ReferenceEquals(candidate.Path, issue.Path)
                && ReferenceEquals(candidate.Rule, issue.Rule)
                && ReferenceEquals(candidate.AttemptedValue, issue.AttemptedValue))
            {
                return true;
            }
        }

        return false;
    }

    private delegate bool IssuePredicate(in ValidationError issue, object? state);
}
