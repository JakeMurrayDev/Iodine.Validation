using System.Globalization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Iodine.Validation.AspNetCore.Tests;

public class ProblemShapingTests
{
    private static readonly Order Invalid = new("", new Address("", "123456"), [new OrderLine("", 0)], "a very long note");

    [Fact]
    public void ToProblem_is_a_400_validation_problem_with_errors_only()
    {
        ValidationProblem problem = OrderValidator.Instance.Validate(Invalid).ToProblem();

        problem.StatusCode.Should().Be(400);
        problem.ProblemDetails.Errors.Keys.Should().Equal("Customer", "Shipping.City", "Lines[0].Sku", "Lines[0].Quantity");
        problem.ProblemDetails.Extensions.Should().BeEmpty();
    }

    [Fact]
    public void Warnings_and_information_go_to_their_own_extensions()
    {
        ValidationProblem problem = OrderValidator.Instance.Validate(Invalid).ToProblem(includeWarnings: true);

        problem.ProblemDetails.Extensions["warnings"].Should().BeEquivalentTo(new Dictionary<string, string[]> { ["Shipping.PostCode"] = ["Post code looks too long."] });
        problem.ProblemDetails.Extensions["info"].Should().BeEquivalentTo(new Dictionary<string, string[]> { ["Note"] = ["Note is long."] });
    }

    [Fact]
    public void ToProblemDetails_takes_any_status_code()
    {
        HttpValidationProblemDetails problem = OrderValidator.Instance.Validate(Invalid).ToProblemDetails(StatusCodes.Status422UnprocessableEntity);

        problem.Status.Should().Be(422);
        problem.Errors.Should().ContainKey("Customer");
    }

    [Fact]
    public void Messages_are_looked_up_in_the_requested_culture()
    {
        var formatter = new CultureFormatter();

        HttpValidationProblemDetails problem = OrderValidator.Instance.Validate(Invalid).ToProblemDetails(formatter: formatter, culture: CultureInfo.GetCultureInfo("fr-FR"));

        problem.Errors["Lines[0].Sku"].Should().Equal("fr-FR");
    }

    [Fact]
    public void Default_culture_is_the_current_UI_culture()
    {
        CultureInfo original = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("de-DE");

            ValidationProblem problem = OrderValidator.Instance.Validate(Invalid).ToProblem(new CultureFormatter());

            problem.ProblemDetails.Errors["Lines[0].Sku"].Should().Equal("de-DE");
        }
        finally
        {
            CultureInfo.CurrentUICulture = original;
        }
    }

    [Fact]
    public void Valid_result_has_no_errors()
    {
        ValidationProblem problem = default(ValidationResult).ToProblem();

        problem.ProblemDetails.Errors.Should().BeEmpty();
    }

    private sealed class CultureFormatter : IValidationMessageFormatter
    {
        public string? GetTemplate(RuleDescriptor rule, CultureInfo culture) => rule.Code == "NotEmpty" ? culture.Name : null;
    }
}
