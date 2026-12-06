using System;
using System.Collections.Generic;
using System.Text;

namespace Iodine.Validation.Testing;

/// <summary>
/// Provides assertions on a <see cref="ValidationResult"/> that work with any test framework.
/// </summary>
/// <remarks>
/// <para>
/// A failed assertion throws <see cref="ValidationAssertionException"/>, whose message lists every issue of the result.
/// The assertions read the result after validation has finished, so they never affect what the code under test allocates.
/// </para>
/// <para>
/// A path is matched exactly, such as <c>Lines[2].Sku</c>; an empty string is the root. The segment <c>[*]</c> matches any one
/// index or key, so <c>Lines[*].Sku</c> matches <c>Lines[0].Sku</c> and <c>Lines[2].Sku</c>.
/// </para>
/// </remarks>
public static class ValidationResultAssertions
{
    /// <summary>
    /// Asserts that the result has no issue of <see cref="Severity.Error"/>. Warnings and info issues are allowed.
    /// </summary>
    /// <param name="result">The result to check.</param>
    /// <returns>The result, so further assertions can follow.</returns>
    /// <exception cref="ValidationAssertionException">The result has an issue of <see cref="Severity.Error"/>.</exception>
    public static ValidationResult ShouldNotHaveErrors(this ValidationResult result)
    {
        ValidationError[] all = result.Errors.ToArray();
        ValidationError[] errors = Filter(all, Severity.Error, null, null);
        if (errors.Length != 0)
        {
            throw IssueText.Failure("Expected no errors, but found " + IssueText.Count(errors.Length, "error") + ".", all);
        }

        return result;
    }

    /// <summary>
    /// Asserts that the result has no issues of any severity.
    /// </summary>
    /// <param name="result">The result to check.</param>
    /// <returns>The result, so further assertions can follow.</returns>
    /// <exception cref="ValidationAssertionException">The result has an issue.</exception>
    public static ValidationResult ShouldNotHaveIssues(this ValidationResult result)
    {
        ValidationError[] all = result.Errors.ToArray();
        if (all.Length != 0)
        {
            throw IssueText.Failure("Expected no issues, but found " + IssueText.Count(all.Length, "issue") + ".", all);
        }

        return result;
    }

    /// <summary>
    /// Asserts that the result has at least one issue of <see cref="Severity.Error"/>.
    /// </summary>
    /// <param name="result">The result to check.</param>
    /// <returns>The result, so further assertions can follow.</returns>
    /// <exception cref="ValidationAssertionException">The result has no issue of <see cref="Severity.Error"/>.</exception>
    public static ValidationResult ShouldHaveErrors(this ValidationResult result)
    {
        ValidationError[] all = result.Errors.ToArray();
        if (Filter(all, Severity.Error, null, null).Length == 0)
        {
            throw IssueText.Failure("Expected at least one error, but found none.", all);
        }

        return result;
    }

    /// <summary>
    /// Asserts that the result has an issue of <see cref="Severity.Error"/> at <paramref name="path"/>.
    /// </summary>
    /// <param name="result">The result to check.</param>
    /// <param name="path">The path of the issue, such as <c>Lines[2].Sku</c> or <c>Lines[*].Sku</c>; an empty string for the root.</param>
    /// <param name="code">The error code the issue must have, such as <c>NotEmpty</c>; <see langword="null"/> for any code.</param>
    /// <returns>The matching issues, which further conditions such as <see cref="IssueAssertion.WithMessage"/> can narrow.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="path"/> is <see langword="null"/>.</exception>
    /// <exception cref="ValidationAssertionException">No issue matches.</exception>
    public static IssueAssertion ShouldHaveError(this ValidationResult result, string path, string? code = null) =>
        ShouldHave(result, Severity.Error, path, code);

    /// <summary>
    /// Asserts that the result has an issue of <see cref="Severity.Warning"/> at <paramref name="path"/>.
    /// </summary>
    /// <param name="result">The result to check.</param>
    /// <param name="path">The path of the issue, such as <c>Lines[2].Sku</c> or <c>Lines[*].Sku</c>; an empty string for the root.</param>
    /// <param name="code">The error code the issue must have; <see langword="null"/> for any code.</param>
    /// <returns>The matching issues, which further conditions can narrow.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="path"/> is <see langword="null"/>.</exception>
    /// <exception cref="ValidationAssertionException">No issue matches.</exception>
    public static IssueAssertion ShouldHaveWarning(this ValidationResult result, string path, string? code = null) =>
        ShouldHave(result, Severity.Warning, path, code);

    /// <summary>
    /// Asserts that the result has an issue of <see cref="Severity.Info"/> at <paramref name="path"/>.
    /// </summary>
    /// <param name="result">The result to check.</param>
    /// <param name="path">The path of the issue, such as <c>Lines[2].Sku</c> or <c>Lines[*].Sku</c>; an empty string for the root.</param>
    /// <param name="code">The error code the issue must have; <see langword="null"/> for any code.</param>
    /// <returns>The matching issues, which further conditions can narrow.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="path"/> is <see langword="null"/>.</exception>
    /// <exception cref="ValidationAssertionException">No issue matches.</exception>
    public static IssueAssertion ShouldHaveInfo(this ValidationResult result, string path, string? code = null) =>
        ShouldHave(result, Severity.Info, path, code);

    /// <summary>
    /// Asserts that the result has an issue of any severity at <paramref name="path"/>.
    /// </summary>
    /// <param name="result">The result to check.</param>
    /// <param name="path">The path of the issue, such as <c>Lines[2].Sku</c> or <c>Lines[*].Sku</c>; an empty string for the root.</param>
    /// <param name="code">The error code the issue must have; <see langword="null"/> for any code.</param>
    /// <returns>The matching issues, which further conditions such as <see cref="IssueAssertion.WithSeverity"/> can narrow.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="path"/> is <see langword="null"/>.</exception>
    /// <exception cref="ValidationAssertionException">No issue matches.</exception>
    public static IssueAssertion ShouldHaveIssue(this ValidationResult result, string path, string? code = null) =>
        ShouldHave(result, null, path, code);

    /// <summary>
    /// Asserts that the result has no issue of <see cref="Severity.Error"/> at <paramref name="path"/>.
    /// </summary>
    /// <param name="result">The result to check.</param>
    /// <param name="path">The path, such as <c>Lines[2].Sku</c> or <c>Lines[*].Sku</c>; an empty string for the root.</param>
    /// <param name="code">The error code to look for; <see langword="null"/> for any code.</param>
    /// <returns>The result, so further assertions can follow.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="path"/> is <see langword="null"/>.</exception>
    /// <exception cref="ValidationAssertionException">An issue matches.</exception>
    /// <remarks>Only the exact path is checked. Use <see cref="ShouldNotHaveErrorsUnder"/> to check a subtree.</remarks>
    public static ValidationResult ShouldNotHaveError(this ValidationResult result, string path, string? code = null) =>
        ShouldNotHave(result, Severity.Error, path, code);

    /// <summary>
    /// Asserts that the result has no issue of <see cref="Severity.Warning"/> at <paramref name="path"/>.
    /// </summary>
    /// <param name="result">The result to check.</param>
    /// <param name="path">The path, such as <c>Lines[2].Sku</c> or <c>Lines[*].Sku</c>; an empty string for the root.</param>
    /// <param name="code">The error code to look for; <see langword="null"/> for any code.</param>
    /// <returns>The result, so further assertions can follow.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="path"/> is <see langword="null"/>.</exception>
    /// <exception cref="ValidationAssertionException">An issue matches.</exception>
    public static ValidationResult ShouldNotHaveWarning(this ValidationResult result, string path, string? code = null) =>
        ShouldNotHave(result, Severity.Warning, path, code);

    /// <summary>
    /// Asserts that the result has no issue of any severity at <paramref name="path"/>.
    /// </summary>
    /// <param name="result">The result to check.</param>
    /// <param name="path">The path, such as <c>Lines[2].Sku</c> or <c>Lines[*].Sku</c>; an empty string for the root.</param>
    /// <param name="code">The error code to look for; <see langword="null"/> for any code.</param>
    /// <returns>The result, so further assertions can follow.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="path"/> is <see langword="null"/>.</exception>
    /// <exception cref="ValidationAssertionException">An issue matches.</exception>
    public static ValidationResult ShouldNotHaveIssue(this ValidationResult result, string path, string? code = null) =>
        ShouldNotHave(result, null, path, code);

    /// <summary>
    /// Asserts that the result has no issue of <see cref="Severity.Error"/> at <paramref name="prefix"/> or below it.
    /// </summary>
    /// <param name="result">The result to check.</param>
    /// <param name="prefix">The path of the subtree, such as <c>Shipping</c> or <c>Lines[*]</c>; an empty string for the whole result.</param>
    /// <returns>The result, so further assertions can follow.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="prefix"/> is <see langword="null"/>.</exception>
    /// <exception cref="ValidationAssertionException">An issue of <see cref="Severity.Error"/> is in the subtree.</exception>
    /// <remarks>
    /// A path is below <paramref name="prefix"/> when it continues it with <c>.</c> or <c>[</c>, so <c>Lines</c> covers
    /// <c>Lines[0].Sku</c> but not <c>LinesTotal</c>.
    /// </remarks>
    public static ValidationResult ShouldNotHaveErrorsUnder(this ValidationResult result, string prefix)
    {
        ArgumentNullException.ThrowIfNull(prefix);

        ValidationError[] all = result.Errors.ToArray();
        var found = new List<ValidationError>();
        foreach (ValidationError issue in all)
        {
            if (issue.Severity == Severity.Error && PathPattern.MatchesSubtree(prefix, issue.Path))
            {
                found.Add(issue);
            }
        }

        if (found.Count != 0)
        {
            var text = new StringBuilder();
            text.Append("Expected no errors at or below ").Append(IssueText.Path(prefix)).Append(", but found ")
                .Append(IssueText.Count(found.Count, "error")).AppendLine(":");
            IssueText.AppendIssues(text, found);
            throw IssueText.Failure(text.ToString().TrimEnd(), all);
        }

        return result;
    }

    private static IssueAssertion ShouldHave(ValidationResult result, Severity? severity, string path, string? code)
    {
        ArgumentNullException.ThrowIfNull(path);

        ValidationError[] all = result.Errors.ToArray();
        ValidationError[] matches = Filter(all, severity, path, code);
        string criteria = IssueText.Criteria(severity, path, code);
        if (matches.Length == 0)
        {
            throw IssueText.Failure("Expected " + IssueText.WithArticle(criteria) + ", but found none.", all);
        }

        return new IssueAssertion(result, all, matches, criteria);
    }

    private static ValidationResult ShouldNotHave(ValidationResult result, Severity? severity, string path, string? code)
    {
        ArgumentNullException.ThrowIfNull(path);

        ValidationError[] all = result.Errors.ToArray();
        ValidationError[] matches = Filter(all, severity, path, code);
        if (matches.Length != 0)
        {
            var text = new StringBuilder();
            text.Append("Expected no ").Append(IssueText.Criteria(severity, path, code)).Append(", but found ")
                .Append(IssueText.Count(matches.Length, IssueText.Noun(severity))).AppendLine(":");
            IssueText.AppendIssues(text, matches);
            throw IssueText.Failure(text.ToString().TrimEnd(), all);
        }

        return result;
    }

    private static ValidationError[] Filter(ValidationError[] all, Severity? severity, string? path, string? code)
    {
        var matches = new List<ValidationError>();
        foreach (ValidationError issue in all)
        {
            if ((severity is null || issue.Severity == severity)
                && (code is null || string.Equals(issue.Code, code, StringComparison.Ordinal))
                && (path is null || PathPattern.Matches(path, issue.Path)))
            {
                matches.Add(issue);
            }
        }

        return [.. matches];
    }
}
