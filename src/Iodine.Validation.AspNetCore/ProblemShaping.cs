using System;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.AspNetCore.Http;

namespace Iodine.Validation.AspNetCore;

internal static class ProblemShaping
{
    internal const string WarningsExtension = "warnings";

    internal const string InfoExtension = "info";

    internal static HttpValidationProblemDetails ToProblemDetails(
        ReadOnlySpan<ValidationError> issues,
        int statusCode,
        IValidationMessageFormatter? formatter,
        CultureInfo? culture,
        bool includeWarnings)
    {
        CultureInfo resolved = culture ?? CultureInfo.CurrentUICulture;
        var problem = new HttpValidationProblemDetails(Group(issues, Severity.Error, formatter, resolved))
        {
            Status = statusCode,
        };

        if (includeWarnings)
        {
            AddExtension(problem, WarningsExtension, issues, Severity.Warning, formatter, resolved);
            AddExtension(problem, InfoExtension, issues, Severity.Info, formatter, resolved);
        }

        return problem;
    }

    internal static Dictionary<string, string[]> Group(ReadOnlySpan<ValidationError> issues, Severity severity, IValidationMessageFormatter? formatter, CultureInfo culture)
    {
        var grouped = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        foreach (ValidationError issue in issues)
        {
            if (issue.Severity != severity)
            {
                continue;
            }

            string path = issue.Path ?? string.Empty;
            if (!grouped.TryGetValue(path, out List<string>? messages))
            {
                messages = [];
                grouped.Add(path, messages);
            }

            messages.Add(issue.FormatMessage(formatter, culture));
        }

        var result = new Dictionary<string, string[]>(grouped.Count, StringComparer.Ordinal);
        foreach (KeyValuePair<string, List<string>> entry in grouped)
        {
            result.Add(entry.Key, entry.Value.ToArray());
        }

        return result;
    }

    internal static string Combine(string? prefix, string path)
    {
        if (string.IsNullOrEmpty(prefix))
        {
            return path;
        }

        if (path.Length == 0)
        {
            return prefix;
        }

        return path[0] == '[' ? string.Concat(prefix, path) : string.Concat(prefix, ".", path);
    }

    private static void AddExtension(
        HttpValidationProblemDetails problem,
        string name,
        ReadOnlySpan<ValidationError> issues,
        Severity severity,
        IValidationMessageFormatter? formatter,
        CultureInfo culture)
    {
        Dictionary<string, string[]> grouped = Group(issues, severity, formatter, culture);
        if (grouped.Count != 0)
        {
            problem.Extensions[name] = grouped;
        }
    }
}
