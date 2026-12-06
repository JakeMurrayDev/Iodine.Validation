using Google.Protobuf.WellKnownTypes;
using Iodine.Validation.Tests.Protos;
using Iodine.Validation.Tests.Protos.Legacy;

namespace Iodine.Validation.Tests.Protobuf;

public class ProtoValidatorTests
{
    private static readonly DateTime Created = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    private static Order ValidOrder() => new()
    {
        OrderId = "o-1",
        CustomerNote = "leave at door",
        Priority = 2,
        ShippingAddress = new Address { StreetLine = "1 Main St", City = "London", PostalCode = "N1" },
        Lines = { new OrderLine { Sku = "ABC", Quantity = 2 }, new OrderLine { Sku = "XYZ", Quantity = 1 } },
        Tags = { "gift", "rush" },
        Status = OrderStatus.Pending,
        CouponCode = "SAVE10",
        MaxItems = 3,
        CreatedAt = Timestamp.FromDateTime(Created),
        ShipBy = Timestamp.FromDateTime(Created.AddDays(2)),
        DeliveryWindow = Duration.FromTimeSpan(TimeSpan.FromHours(4)),
        Card = new Card { CardNumber = "4111111111111111" },
        DisplayName = "Ada",
        Notes = { new Order.Types.Note { NoteText = "fragile" } },
    };

    private static string[] Issues(ValidationResult result) =>
        [.. result.Errors.ToArray().Select(e => e.Path + ":" + e.Code + (e.Severity == Severity.Error ? "" : ":" + e.Severity))];

    [Fact]
    public void Valid_message_has_no_issues()
    {
        Order order = ValidOrder();

        ProtoOrderValidator.Instance.Validate(order).IsValid.Should().BeTrue();
        ProtoOrderValidator.Instance.IsValid(order).Should().BeTrue();
        ProtoJsonOrderValidator.Instance.Validate(order).IsValid.Should().BeTrue();
    }

    [Fact]
    public void Valid_message_allocates_nothing()
    {
        Order order = ValidOrder();

        AllocationAssert.NoAllocations(() => ProtoOrderValidator.Instance.Validate(order));
        AllocationAssert.NoAllocations(() => ProtoOrderValidator.Instance.IsValid(order));
        AllocationAssert.NoAllocations(() => ProtoJsonOrderValidator.Instance.Validate(order));
    }

    [Fact]
    public void Non_empty_maps_allocate_only_their_enumerators()
    {
        Order order = ValidOrder();
        order.Labels.Add("gift", "yes");
        order.LinesBySku.Add("ABC", new OrderLine { Sku = "ABC", Quantity = 1 });

        long validate = AllocationAssert.Measure(() => ProtoOrderValidator.Instance.Validate(order));
        long enumerators = AllocationAssert.Measure(() =>
        {
            foreach (KeyValuePair<string, string> pair in order.Labels)
            {
                GC.KeepAlive(pair.Key);
            }

            foreach (KeyValuePair<string, OrderLine> pair in order.LinesBySku)
            {
                GC.KeepAlive(pair.Key);
            }
        });

        ProtoOrderValidator.Instance.Validate(order).IsValid.Should().BeTrue();
        validate.Should().Be(enumerators, "a MapField enumerator is a class, so each non-empty map allocates one (ADR 0030)");
    }

    [Fact]
    public void Invalid_message_reports_proto_field_names()
    {
        var order = new Order
        {
            ShippingAddress = new Address { PostalCode = "TOO-LONG-CODE" },
            Lines = { new OrderLine { Sku = "", Quantity = 0 } },
            Tags = { "ok", "too-long" },
            Labels = { { "gift", "way-too-long-label" } },
            LinesBySku = { { "Q\"1", new OrderLine { Sku = "Q1", Quantity = 0 } } },
            Status = (OrderStatus)42,
            CouponCode = "TOO-LONG-COUPON",
            MaxItems = 0,
            ShipBy = Timestamp.FromDateTime(Created),
            CreatedAt = Timestamp.FromDateTime(Created.AddDays(1)),
            DeliveryWindow = new Duration { Seconds = -5 },
            VoucherCode = "X-1",
            DisplayName = "A display name that is long",
            Notes = { new Order.Types.Note() },
        };

        ValidationResult result = ProtoOrderValidator.Instance.Validate(order);

        ProtoOrderValidator.Instance.IsValid(order).Should().BeFalse();
        Issues(result).Should().Equal(
            [
                "order_id:NotEmpty",
                "customer_note:NotNull",
                "priority:NotNull",
                "shipping_address.city:NotEmpty",
                "shipping_address.postal_code:MaximumLength",
                "lines[0].sku:NotEmpty",
                "lines[0].quantity:GreaterThan",
                "tags[1]:MaximumLength",
                "labels[\"gift\"]:LabelTooLong",
                "lines_by_sku[\"Q\\\"1\"].quantity:GreaterThan",
                "status:IsInEnum",
                "coupon_code:MaximumLength",
                "max_items:GreaterThan",
                "ship_by:GreaterThan",
                "delivery_window:NegativeWindow",
                "voucher_code:StartsWith",
                "display_name:MaximumLength",
                "notes[0]:EmptyNote",
            ]);
    }

    [Fact]
    public void Presence_distinguishes_unset_from_default_values()
    {
        Order order = ValidOrder();
        order.CustomerNote = "";
        order.Priority = 0;

        Issues(ProtoOrderValidator.Instance.Validate(order)).Should().Equal(["priority:InclusiveBetween"]);

        order.ClearCustomerNote();
        order.ClearPriority();

        Issues(ProtoOrderValidator.Instance.Validate(order)).Should().Equal(["customer_note:NotNull", "priority:NotNull"]);
    }

    [Fact]
    public void Unset_message_and_wrapper_fields_are_null()
    {
        Order order = ValidOrder();
        order.ShippingAddress = null;
        order.CreatedAt = null;
        order.CouponCode = null;
        order.MaxItems = null;

        Issues(ProtoOrderValidator.Instance.Validate(order)).Should().Equal(["shipping_address:NotNull", "created_at:NotNull"]);
    }

    [Fact]
    public void Proto_enums_reject_unknown_and_unspecified_values()
    {
        Order order = ValidOrder();
        order.Status = OrderStatus.Unspecified;

        Issues(ProtoOrderValidator.Instance.Validate(order)).Should().Equal(["status:NotEmpty"]);
    }

    [Fact]
    public void OneOf_applies_only_the_rules_of_the_set_case()
    {
        Order order = ValidOrder();
        order.Card = new Card { CardNumber = "123" };
        Issues(ProtoOrderValidator.Instance.Validate(order)).Should().Equal(["card.card_number:Length"]);

        order.BankTransfer = new BankTransfer();
        Issues(ProtoOrderValidator.Instance.Validate(order)).Should().Equal(["bank_transfer.iban:NotEmpty"]);

        order.VoucherCode = "V-1";
        ProtoOrderValidator.Instance.Validate(order).IsValid.Should().BeTrue();

        order.ClearPayment();
        Issues(ProtoOrderValidator.Instance.Validate(order)).Should().Equal(["payment:PaymentRequired"]);
    }

    [Fact]
    public void OneOf_otherwise_covers_the_unhandled_cases()
    {
        Order order = ValidOrder();
        order.OrderId = "";
        ProtoJsonOrderValidator.Instance.Validate(order).IsValid.Should().BeTrue();

        order.VoucherCode = "V-1";
        Issues(ProtoJsonOrderValidator.Instance.Validate(order)).Should().Equal([":OrderIdRequired"]);

        order.ClearPayment();
        Issues(ProtoJsonOrderValidator.Instance.Validate(order)).Should().Equal([":OrderIdRequired"]);
    }

    [Fact]
    public void ProtoJson_naming_uses_json_names()
    {
        Order order = ValidOrder();
        order.DisplayName = "A display name that is long";
        order.ShippingAddress.PostalCode = "TOO-LONG-CODE";
        order.Lines.Add(new OrderLine());
        order.Card.CardNumber = "";

        Issues(ProtoJsonOrderValidator.Instance.Validate(order)).Should().Equal(
            ["title:MaximumLength", "shippingAddress.postalCode:MaximumLength", "lines[2].sku:NotEmpty", "card.cardNumber:NotEmpty"]);
    }

    [Fact]
    public void Shaping_groups_and_nests_proto_paths()
    {
        Order order = ValidOrder();
        order.Lines[1].Sku = "";
        order.Labels.Add("note", "this label is too long");

        ValidationResult result = ProtoOrderValidator.Instance.Validate(order);

        result.ToDictionary().Keys.Should().Equal(["lines[1].sku", "labels[\"note\"]"]);
        ErrorNode root = result.ToTree();
        root.Children.Select(c => c.Name).Should().Equal(["lines", "labels"]);
        root.Children[0].Children.Single().Name.Should().Be("[1]");
        root.Children[0].Children.Single().Children.Single().Name.Should().Be("sku");
        root.Children[1].Children.Single().Name.Should().Be("[\"note\"]");
        result.ForPathPrefix("lines[1]").Length.Should().Be(1);
    }

    [Fact]
    public void Proto2_optional_and_required_fields_check_presence()
    {
        var customer = new LegacyCustomer();

        Issues(LegacyCustomerValidator.Instance.Validate(customer)).Should().Equal(["customer_id:NotNull", "full_name:NotNull"]);

        customer.CustomerId = 7;
        customer.FullName = " ";
        customer.LoyaltyPoints = 10;

        Issues(LegacyCustomerValidator.Instance.Validate(customer)).Should().Equal(["full_name:NotEmpty", "loyalty_points:Null:Warning"]);
        LegacyCustomerValidator.Instance.IsValid(customer).Should().BeFalse();

        customer.FullName = "Ada";
        LegacyCustomerValidator.Instance.Validate(customer).IsValid.Should().BeTrue();
        AllocationAssert.NoAllocations(() => LegacyCustomerValidator.Instance.IsValid(customer));
    }
}
