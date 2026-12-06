using System.Globalization;
using Iodine.Validation.Testing;
using Iodine.Validation.Tests.Results;

namespace Iodine.Validation.Tests.Assertions;

public class IssueAssertionTests
{
    private static readonly RuleDescriptor Required = TestRules.Create("NotEmpty", template: "{DisplayName} is required.", displayName: "Email address", propertyName: "Email");

    private static readonly RuleDescriptor Format = TestRules.Create("EmailAddress", template: "{DisplayName} is not an email.", displayName: "Email address", propertyName: "Email");

    private static readonly RuleDescriptor Max = TestRules.Create("MaximumLength", template: "At most {MaxLength}.", args: [new RuleArg("MaxLength", 10)]);

    private static readonly RuleDescriptor Weak = TestRules.Create("Weak", Severity.Warning, template: "{DisplayName} is weak.", displayName: "Password");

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
        ("Email", Required, ""),
        ("Email", Format, ""),
        ("Name", Max, "a very long name"),
        ("Email", Weak, null));

    private static string Failure(Action assertion) =>
        assertion.Should().Throw<ValidationAssertionException>().Which.Message;

    [Fact]
    public void Conditions_narrow_the_matching_issues()
    {
        IssueAssertion assertion = Sample().ShouldHaveError("Email");
        assertion.Matches.Should().HaveCount(2);

        assertion.WithMessage("Email address is not an email.").Matches.Should().ContainSingle()
            .Which.Code.Should().Be("EmailAddress");
    }

    [Fact]
    public void With_message_compares_the_whole_formatted_message()
    {
        Sample().ShouldHaveError("Email", "NotEmpty").WithMessage("Email address is required.");

        Failure(() => Sample().ShouldHaveError("Email", "NotEmpty").WithMessage("Email is required.")).Should().Be(
            """
            Expected an error at "Email" with code "NotEmpty" with message "Email is required.", but the matching error at "Email" with code "NotEmpty" has a different message:
              - Email: NotEmpty (Error) "Email address is required.", attempted value ""
            The result has 4 issues:
              - Email: NotEmpty (Error) "Email address is required.", attempted value ""
              - Email: EmailAddress (Error) "Email address is not an email.", attempted value ""
              - Name: MaximumLength (Error) "At most 10.", attempted value "a very long name"
              - Email: Weak (Warning) "Password is weak."
            """);
    }

    [Fact]
    public void Failure_lists_every_candidate_when_several_matched()
    {
        Failure(() => Sample().ShouldHaveError("Email").WithMessage("nope")).Should().StartWith(
            """
            Expected an error at "Email" with message "nope", but the 2 matching issues have a different message:
              - Email: NotEmpty (Error) "Email address is required.", attempted value ""
              - Email: EmailAddress (Error) "Email address is not an email.", attempted value ""
            The result has 4 issues:
            """);
    }

    [Fact]
    public void With_message_uses_the_formatter_and_culture()
    {
        var formatter = new DictionaryMessageFormatter(new Dictionary<string, string>
        {
            ["NotEmpty_Error"] = "{DisplayName} ist erforderlich.",
        });

        Sample().ShouldHaveError("Email", "NotEmpty")
            .WithMessage("Email address ist erforderlich.", formatter, CultureInfo.GetCultureInfo("de-DE"));
        Failure(() => Sample().ShouldHaveError("Email", "NotEmpty").WithMessage("x", formatter)).Should()
            .Contain("  - Email: NotEmpty (Error) \"Email address ist erforderlich.\"");
    }

    [Fact]
    public void With_message_containing_matches_a_substring()
    {
        Sample().ShouldHaveError("Name").WithMessageContaining("10");

        Failure(() => Sample().ShouldHaveError("Name").WithMessageContaining("20")).Should().StartWith(
            "Expected an error at \"Name\" with a message containing \"20\", but the matching error at \"Name\" has a different message:");
    }

    [Fact]
    public void With_code_and_severity_narrow_by_rule()
    {
        Sample().ShouldHaveIssue("Email").WithCode("Weak").WithSeverity(Severity.Warning).Single().Code.Should().Be("Weak");

        Failure(() => Sample().ShouldHaveIssue("Name").WithSeverity(Severity.Warning)).Should().StartWith(
            "Expected an issue at \"Name\" with severity Warning, but the matching issue at \"Name\" has a different severity:");
        Failure(() => Sample().ShouldHaveError("Name").WithCode("MinimumLength")).Should().StartWith(
            "Expected an error at \"Name\" with code \"MinimumLength\", but the matching error at \"Name\" has a different code:");
    }

    [Fact]
    public void With_attempted_value_compares_with_equals()
    {
        ValidationResult result = Result(("Total", Max, 42), ("Name", Max, null));

        result.ShouldHaveError("Total").WithAttemptedValue(42);
        result.ShouldHaveError("Name").WithAttemptedValue(null);
        Failure(() => result.ShouldHaveError("Total").WithAttemptedValue(41)).Should().StartWith(
            """
            Expected an error at "Total" with attempted value 41, but the matching error at "Total" has a different attempted value:
              - Total: MaximumLength (Error) "At most 10.", attempted value 42
            """);
        Failure(() => result.ShouldHaveError("Total").WithAttemptedValue("42")).Should().StartWith(
            "Expected an error at \"Total\" with attempted value \"42\"");
    }

    [Fact]
    public void With_display_name_and_argument_read_the_rule_descriptor()
    {
        Sample().ShouldHaveError("Email").WithDisplayName("Email address");
        Sample().ShouldHaveError("Name").WithArgument("MaxLength", 10);

        Failure(() => Sample().ShouldHaveError("Name").WithDisplayName("Full name")).Should().StartWith(
            "Expected an error at \"Name\" with display name \"Full name\", but the matching error at \"Name\" has a different display name:");
        Failure(() => Sample().ShouldHaveError("Name").WithArgument("MaxLength", 11)).Should().StartWith(
            "Expected an error at \"Name\" with argument MaxLength = 11, but the matching error at \"Name\" has different arguments:");
        Failure(() => Sample().ShouldHaveError("Name").WithArgument("MinLength", 10)).Should().StartWith(
            "Expected an error at \"Name\" with argument MinLength = 10");
    }

    [Fact]
    public void Single_requires_exactly_one_match()
    {
        Sample().ShouldHaveError("Name").Single().Path.Should().Be("Name");

        Failure(() => Sample().ShouldHaveError("Email").Single()).Should().StartWith(
            """
            Expected exactly one error at "Email", but found 2:
              - Email: NotEmpty (Error) "Email address is required.", attempted value ""
              - Email: EmailAddress (Error) "Email address is not an email.", attempted value ""
            The result has 4 issues:
            """);
    }

    [Fact]
    public void Only_rejects_any_other_issue()
    {
        Result(("Name", Max, null)).ShouldHaveError("Name").Only().IsValid.Should().BeFalse();
        Result(("Name", Max, null), ("Name", Max, null)).ShouldHaveError("Name").Only();

        Failure(() => Sample().ShouldHaveError("Email", "NotEmpty").Only()).Should().StartWith(
            """
            Expected only errors at "Email" with code "NotEmpty", but also found 3 other issues:
              - Email: EmailAddress (Error) "Email address is not an email.", attempted value ""
              - Name: MaximumLength (Error) "At most 10.", attempted value "a very long name"
              - Email: Weak (Warning) "Password is weak."
            The result has 4 issues:
            """);
    }

    [Fact]
    public void And_returns_to_the_result_for_further_assertions()
    {
        Sample()
            .ShouldHaveError("Email", "NotEmpty").WithMessage("Email address is required.").And
            .ShouldHaveError("Name", "MaximumLength").And
            .ShouldHaveWarning("Email", "Weak").And
            .ShouldNotHaveError("Password");
    }

    [Fact]
    public void Null_arguments_are_rejected()
    {
        IssueAssertion assertion = Sample().ShouldHaveError("Email");

        FluentActions.Invoking(() => assertion.WithCode(null!)).Should().Throw<ArgumentNullException>();
        FluentActions.Invoking(() => assertion.WithMessage(null!)).Should().Throw<ArgumentNullException>();
        FluentActions.Invoking(() => assertion.WithMessageContaining(null!)).Should().Throw<ArgumentNullException>();
        FluentActions.Invoking(() => assertion.WithDisplayName(null!)).Should().Throw<ArgumentNullException>();
        FluentActions.Invoking(() => assertion.WithArgument(null!, 1)).Should().Throw<ArgumentNullException>();
    }
}
