using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Iodine.Validation.Testing;

internal static class IssueText
{
    public static string Noun(Severity? severity) => severity switch
    {
        Severity.Error => "error",
        Severity.Warning => "warning",
        Severity.Info => "info issue",
        _ => "issue",
    };

    public static string Criteria(Severity? severity, string path, string? code)
    {
        var text = new StringBuilder();
        text.Append(Noun(severity)).Append(" at ").Append(Path(path));
        if (code is not null)
        {
            text.Append(" with code ").Append(Quote(code));
        }

        return text.ToString();
    }

    public static string WithArticle(string criteria) =>
        (criteria.StartsWith("warning", StringComparison.Ordinal) ? "a " : "an ") + criteria;

    public static string Plural(string criteria)
    {
        int space = criteria.IndexOf(" at ", StringComparison.Ordinal);
        return criteria[..space] + "s" + criteria[space..];
    }

    public static string Path(string path) => path.Length == 0 ? "the root" : Quote(path);

    public static string Quote(string value) => "\"" + value + "\"";

    public static string Value(object? value) => value switch
    {
        null => "null",
        string s => Quote(s),
        IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
        _ => value.ToString() ?? string.Empty,
    };

    public static string Message(in ValidationError issue, IValidationMessageFormatter? formatter, CultureInfo? culture) =>
        issue.FormatMessage(formatter, culture);

    public static void AppendIssue(StringBuilder text, in ValidationError issue, IValidationMessageFormatter? formatter = null, CultureInfo? culture = null)
    {
        text.Append("  - ")
            .Append(issue.Path.Length == 0 ? "(root)" : issue.Path)
            .Append(": ")
            .Append(issue.Code)
            .Append(" (")
            .Append(issue.Severity.ToString())
            .Append(") ")
            .Append(Quote(Message(issue, formatter, culture)));
        if (issue.AttemptedValue is not null)
        {
            text.Append(", attempted value ").Append(Value(issue.AttemptedValue));
        }

        text.AppendLine();
    }

    public static void AppendIssues(StringBuilder text, IReadOnlyList<ValidationError> issues, IValidationMessageFormatter? formatter = null, CultureInfo? culture = null)
    {
        for (int i = 0; i < issues.Count; i++)
        {
            AppendIssue(text, issues[i], formatter, culture);
        }
    }

    public static void AppendResult(StringBuilder text, IReadOnlyList<ValidationError> all)
    {
        if (all.Count == 0)
        {
            text.Append("The result has no issues.");
            return;
        }

        text.Append("The result has ").Append(Count(all.Count, "issue")).AppendLine(":");
        AppendIssues(text, all);
    }

    public static string Count(int count, string noun) =>
        count.ToString(CultureInfo.InvariantCulture) + " " + (count == 1 ? noun : noun + "s");

    public static ValidationAssertionException Failure(string headline, IReadOnlyList<ValidationError> all)
    {
        var text = new StringBuilder();
        text.AppendLine(headline);
        AppendResult(text, all);
        return new ValidationAssertionException(text.ToString().TrimEnd());
    }
}
