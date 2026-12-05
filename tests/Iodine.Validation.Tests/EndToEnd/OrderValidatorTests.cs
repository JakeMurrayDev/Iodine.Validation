namespace Iodine.Validation.Tests.EndToEnd;

public class OrderValidatorTests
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
    public void Valid_order_has_no_issues()
    {
        ValidationResult result = OrderValidator.Instance.Validate(ValidOrder());

        Assert.True(result.IsValid);
        Assert.Equal(0, result.Errors.Length);
        Assert.True(OrderValidator.Instance.IsValid(ValidOrder()));
    }

    [Fact]
    public void Invalid_order_reports_every_property_with_paths()
    {
        Order order = ValidOrder() with
        {
            Customer = "",
            Email = "nope",
            Total = 3,
            Status = (OrderStatus)42,
            IsCompany = true,
            Shipping = new Address("", "x"),
            Lines = [new OrderLine("ABC", 0), new OrderLine("", 1)],
            Tags = ["ok", "waytoolongtag"],
            End = new DateOnly(2025, 1, 1),
        };

        ValidationResult result = OrderValidator.Instance.Validate(order);

        Assert.False(result.IsValid);
        Assert.False(OrderValidator.Instance.IsValid(order));
        string[] issues = [.. result.Errors.ToArray().Select(e => e.Path + ":" + e.Code + ":" + e.Severity)];
        Assert.Equal(
            [
                "Customer:NotEmpty:Error",
                "Email:EmailAddress:Error",
                "Total:Even:Error",
                "Status:IsInEnum:Error",
                "VatNumber:NotEmpty:Error",
                "Shipping.City:NotEmpty:Error",
                "Shipping.PostCode:Matches:Warning",
                "Lines[0].Quantity:GreaterThan:Error",
                "Lines[1].Sku:NotEmpty:Error",
                "Tags[1]:MaximumLength:Error",
                "End:GreaterThan:Error",
            ],
            issues);
        Assert.Equal("nope", result.ForPath("Email")[0].AttemptedValue);
        Assert.Equal("Customer name must not be empty.", result.ForPath("Customer")[0].FormatMessage());
    }

    [Fact]
    public void Rules_outside_a_requested_set_do_not_run()
    {
        ValidationResult result = OrderValidator.Instance.Validate(ValidOrder(), OrderValidator.Sets.Bulk);

        Assert.Equal(["Total"], [.. result.Errors.ToArray().Select(e => e.Path)]);
    }

    [Fact]
    public void Rule_sets_propagate_to_children_by_name()
    {
        ValidationResult result = OrderValidator.Instance.Validate(ValidOrder(), OrderValidator.Sets.Default | OrderValidator.Sets.Bulk);

        string[] paths = [.. result.Errors.ToArray().Select(e => e.Path)];
        Assert.Equal(["Lines[0].Quantity", "Lines[1].Quantity", "Total"], paths);
    }

    [Fact]
    public void Validate_and_IsValid_allocate_nothing_on_valid_input()
    {
        Order order = ValidOrder();

        Address address = order.Shipping!;
        OrderLine line = order.Lines[0];
        Assert.Equal(0, AllocationAssert.Measure(() => AddressValidator.Instance.Validate(address)));
        Assert.Equal(0, AllocationAssert.Measure(() => OrderLineValidator.Instance.Validate(line)));
        AllocationAssert.NoAllocations(() => OrderValidator.Instance.Validate(order));
        AllocationAssert.NoAllocations(() => OrderValidator.Instance.IsValid(order));
        Order bulk = order with { Total = 2000, Lines = [new OrderLine("ABC123", 100), new OrderLine("XYZ", 200)] };
        AllocationAssert.NoAllocations(() => OrderValidator.Instance.Validate(bulk, OrderValidator.Sets.Default | OrderValidator.Sets.Bulk));
    }
}
