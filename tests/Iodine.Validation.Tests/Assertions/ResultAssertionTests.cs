using Iodine.Validation.Testing;
using Iodine.Validation.Tests.Results;

namespace Iodine.Validation.Tests.Assertions;

public class ResultAssertionTests
{
    private static readonly RuleDescriptor Required = TestRules.Create("NotEmpty", template: "{DisplayName} is required.", displayName: "Email");

    private static readonly RuleDescriptor Format = TestRules.Create("EmailAddress", template: "{DisplayName} is not an email.", displayName: "Email");

    private static readonly RuleDescriptor Max = TestRules.Create("MaximumLength", template: "At most {MaxLength}.", args: [new RuleArg("MaxLength", 10)]);

    private static readonly RuleDescriptor Weak = TestRules.Create("Weak", Severity.Warning, template: "{DisplayName} is weak.", displayName: "Password");

    private static readonly RuleDescriptor Note = TestRules.Create("Note", Severity.Info, template: "Noted.");

    private static ValidationResult Result(params (string Path, RuleDescriptor Rule, object? Value)[] issues)
    {
        var collector = new ErrorCollector();
        foreach ((string path, RuleDescriptor rule, object? value) in issues)
        {
            collector.Add(path, rule, value);
        }

        return collector.ToResult();
    }

    private static ValidationResult Sample() => Result(
        ("Email", Format, "nope"),
        ("Lines[0].Sku", Max, null),
        ("Lines[2].Sku", Max, null),
        ("Password", Weak, null),
        ("", Note, null));

    private static string Failure(Action assertion) =>
        assertion.Should().Throw<ValidationAssertionException>().Which.Message;

    [Fact]
    public void Valid_result_passes_every_negative_assertion()
    {
        ValidationResult result = default;

        result.ShouldNotHaveErrors().ShouldNotHaveIssues().ShouldNotHaveError("Email").ShouldNotHaveErrorsUnder("");
    }

    [Fact]
    public void Should_not_have_errors_allows_warnings_but_not_errors()
    {
        Result(("Password", Weak, null)).ShouldNotHaveErrors();

        Failure(() => Sample().ShouldNotHaveErrors()).Should().Be(
            """
            Expected no errors, but found 3 errors.
            The result has 5 issues:
              - Email: EmailAddress (Error) "Email is not an email.", attempted value "nope"
              - Lines[0].Sku: MaximumLength (Error) "At most 10."
              - Lines[2].Sku: MaximumLength (Error) "At most 10."
              - Password: Weak (Warning) "Password is weak."
              - (root): Note (Info) "Noted."
            """);
    }

    [Fact]
    public void Should_not_have_issues_rejects_warnings()
    {
        Failure(() => Result(("Password", Weak, null)).ShouldNotHaveIssues()).Should().Be(
            """
            Expected no issues, but found 1 issue.
            The result has 1 issue:
              - Password: Weak (Warning) "Password is weak."
            """);
    }

    [Fact]
    public void Should_have_errors_needs_an_error()
    {
        Sample().ShouldHaveErrors();

        Failure(() => default(ValidationResult).ShouldHaveErrors()).Should().Be(
            """
            Expected at least one error, but found none.
            The result has no issues.
            """);
    }

    [Fact]
    public void Should_have_error_matches_path_and_code()
    {
        ValidationResult result = Sample();

        result.ShouldHaveError("Email").Matches.Should().ContainSingle();
        result.ShouldHaveError("Email", "EmailAddress").Single().AttemptedValue.Should().Be("nope");
        result.ShouldHaveError("Lines[2].Sku", "MaximumLength");
    }

    [Fact]
    public void Should_have_error_reports_every_issue_when_none_match()
    {
        Failure(() => Result(("Email", Format, null)).ShouldHaveError("Email", "NotEmpty")).Should().Be(
            """
            Expected an error at "Email" with code "NotEmpty", but found none.
            The result has 1 issue:
              - Email: EmailAddress (Error) "Email is not an email."
            """);
    }

    [Fact]
    public void Should_have_error_ignores_issues_of_other_severities()
    {
        Failure(() => Sample().ShouldHaveError("Password")).Should().StartWith("Expected an error at \"Password\", but found none.");
        Sample().ShouldHaveWarning("Password", "Weak");
        Sample().ShouldHaveInfo("", "Note");
        Sample().ShouldHaveIssue("Password").WithSeverity(Severity.Warning);
    }

    [Fact]
    public void Root_path_is_the_empty_string()
    {
        Failure(() => Sample().ShouldHaveError("")).Should().StartWith("Expected an error at the root, but found none.");
        Failure(() => default(ValidationResult).ShouldHaveWarning("Name")).Should().StartWith("Expected a warning at \"Name\", but found none.");
        Failure(() => default(ValidationResult).ShouldHaveInfo("Name")).Should().StartWith("Expected an info issue at \"Name\", but found none.");
    }

    [Fact]
    public void Paths_are_matched_exactly()
    {
        ValidationResult result = Sample();

        Failure(() => result.ShouldHaveError("Lines")).Should().StartWith("Expected an error at \"Lines\", but found none.");
        Failure(() => result.ShouldHaveError("email")).Should().StartWith("Expected an error at \"email\"");
        result.ShouldNotHaveError("Lines[1].Sku");
    }

    [Fact]
    public void Wildcard_segment_matches_any_index_or_key()
    {
        ValidationResult result = Result(
            ("Lines[0].Sku", Max, null),
            ("Lines[12].Sku", Max, null),
            ("Settings[\"a].b\"].Value", Required, null),
            ("Grid[1][2]", Required, null));

        result.ShouldHaveError("Lines[*].Sku").Matches.Should().HaveCount(2);
        result.ShouldHaveError("Settings[*].Value").Single();
        result.ShouldHaveError("Grid[*][*]").Single();
        result.ShouldNotHaveError("Lines[*]").ShouldNotHaveError("Lines[*].Sku[*]").ShouldNotHaveError("Grid[*]");
    }

    [Fact]
    public void Should_not_have_error_lists_the_offending_issues()
    {
        Failure(() => Sample().ShouldNotHaveError("Lines[*].Sku")).Should().StartWith(
            """
            Expected no error at "Lines[*].Sku", but found 2 errors:
              - Lines[0].Sku: MaximumLength (Error) "At most 10."
              - Lines[2].Sku: MaximumLength (Error) "At most 10."
            The result has 5 issues:
            """);
    }

    [Fact]
    public void Should_not_have_error_with_code_allows_other_codes()
    {
        ValidationResult result = Sample();

        result.ShouldNotHaveError("Email", "NotEmpty").ShouldNotHaveError("Password");
        Failure(() => result.ShouldNotHaveError("Email", "EmailAddress")).Should().StartWith(
            "Expected no error at \"Email\" with code \"EmailAddress\", but found 1 error:");
    }

    [Fact]
    public void Should_not_have_warning_and_issue_check_their_severity()
    {
        ValidationResult result = Sample();

        result.ShouldNotHaveWarning("Email").ShouldNotHaveIssue("Name");
        Failure(() => result.ShouldNotHaveWarning("Password")).Should().StartWith("Expected no warning at \"Password\", but found 1 warning:");
        Failure(() => result.ShouldNotHaveIssue("")).Should().StartWith("Expected no issue at the root, but found 1 issue:");
    }

    [Fact]
    public void Should_not_have_errors_under_checks_a_subtree()
    {
        ValidationResult result = Result(("LinesTotal", Required, null), ("Lines[0].Sku", Max, null), ("Password", Weak, null));

        result.ShouldNotHaveErrorsUnder("Line").ShouldNotHaveErrorsUnder("Password").ShouldNotHaveErrorsUnder("Lines[1]");
        Failure(() => result.ShouldNotHaveErrorsUnder("Lines")).Should().StartWith(
            """
            Expected no errors at or below "Lines", but found 1 error:
              - Lines[0].Sku: MaximumLength (Error) "At most 10."
            The result has 3 issues:
            """);
        Failure(() => result.ShouldNotHaveErrorsUnder("Lines[*]")).Should().StartWith("Expected no errors at or below \"Lines[*]\"");
        Failure(() => result.ShouldNotHaveErrorsUnder("")).Should().StartWith("Expected no errors at or below the root, but found 2 errors:");
    }

    [Fact]
    public void Null_paths_are_rejected()
    {
        ValidationResult result = Sample();

        FluentActions.Invoking(() => result.ShouldHaveError(null!)).Should().Throw<ArgumentNullException>();
        FluentActions.Invoking(() => result.ShouldNotHaveError(null!)).Should().Throw<ArgumentNullException>();
        FluentActions.Invoking(() => result.ShouldNotHaveErrorsUnder(null!)).Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void Failures_are_plain_exceptions_any_test_framework_reports()
    {
        Exception exception = FluentActions.Invoking(() => Sample().ShouldNotHaveErrors()).Should().Throw<ValidationAssertionException>().Which;

        exception.Should().BeAssignableTo<Exception>();
        exception.InnerException.Should().BeNull();
        new ValidationAssertionException().Message.Should().NotBeEmpty();
        new ValidationAssertionException("x", exception).InnerException.Should().BeSameAs(exception);
    }
}
