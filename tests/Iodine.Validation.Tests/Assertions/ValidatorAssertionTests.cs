using Iodine.Validation.Testing;
using Iodine.Validation.Tests.EndToEnd;

namespace Iodine.Validation.Tests.Assertions;

public class ValidatorAssertionTests
{
    private static Order ValidOrder() => new(
        "Ada",
        "ada@example.com",
        100,
        OrderStatus.Open,
        false,
        null,
        new Address("London", "12345"),
        [new OrderLine("ABC123", 2), new OrderLine("XYZ", 1)],
        ["a", "b"],
        new DateOnly(2026, 1, 1),
        new DateOnly(2026, 2, 1));

    [Fact]
    public void Should_accept_returns_the_validated_value()
    {
        Order order = ValidOrder();

        Validated<Order> validated = OrderValidator.Instance.ShouldAccept(order);

        validated.Value.Should().BeSameAs(order);
    }

    [Fact]
    public void Should_accept_allows_warnings()
    {
        Order order = ValidOrder() with { Shipping = new Address("London", "x") };

        OrderValidator.Instance.ShouldAccept(order);
        OrderValidator.Instance.Validate(order).ShouldNotHaveErrors().ShouldHaveWarning("Shipping.PostCode", "Matches");
    }

    [Fact]
    public void Should_accept_on_a_valid_value_allocates_nothing()
    {
        Order order = ValidOrder();
        IValidator<Order> validator = OrderValidator.Instance;

        AllocationAssert.NoAllocations(() => validator.ShouldAccept(order));
    }

    [Fact]
    public void Should_accept_lists_the_errors_of_an_invalid_value()
    {
        Order order = ValidOrder() with { Customer = "", Email = "nope" };

        FluentActions.Invoking(() => OrderValidator.Instance.ShouldAccept(order))
            .Should().Throw<ValidationAssertionException>().Which.Message.Should().Be(
            """
            Expected the value to be valid, but found 2 errors.
            The result has 2 issues:
              - Customer: NotEmpty (Error) "Customer name must not be empty."
              - Email: EmailAddress (Error) "Email is not a valid email address.", attempted value "nope"
            """);
    }

    [Fact]
    public void Should_reject_returns_the_result_for_further_assertions()
    {
        Order order = ValidOrder() with
        {
            Customer = "",
            Email = "nope",
            Shipping = new Address("", "x"),
            Lines = [new OrderLine("ABC", 0), new OrderLine("", 1)],
        };

        OrderValidator.Instance.ShouldReject(order)
            .ShouldHaveError("Customer", "NotEmpty").WithMessage("Customer name must not be empty.").WithDisplayName("Customer name").And
            .ShouldHaveError("Email", "EmailAddress").WithAttemptedValue("nope").And
            .ShouldHaveError("Shipping.City", "NotEmpty").And
            .ShouldHaveWarning("Shipping.PostCode", "Matches").And
            .ShouldHaveError("Lines[*].Quantity", "GreaterThan").WithArgument("ComparisonValue", 0).Single().Path.Should().Be("Lines[0].Quantity");
    }

    [Fact]
    public void Should_reject_fails_for_a_valid_value()
    {
        FluentActions.Invoking(() => OrderValidator.Instance.ShouldReject(ValidOrder()))
            .Should().Throw<ValidationAssertionException>().Which.Message.Should().Be(
            """
            Expected the value to be invalid, but found no errors.
            The result has no issues.
            """);
    }

    [Fact]
    public void Validator_must_not_be_null()
    {
        IValidator<Order> validator = null!;

        FluentActions.Invoking(() => validator.ShouldAccept(ValidOrder())).Should().Throw<ArgumentNullException>();
        FluentActions.Invoking(() => validator.ShouldReject(ValidOrder())).Should().Throw<ArgumentNullException>();
    }
}
