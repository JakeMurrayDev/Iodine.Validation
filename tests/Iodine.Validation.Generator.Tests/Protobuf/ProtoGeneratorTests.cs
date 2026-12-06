using Iodine.Validation.Generator.Tests.Parsing;
using Microsoft.CodeAnalysis;

namespace Iodine.Validation.Generator.Tests.Protobuf;

public class ProtoGeneratorTests
{
    private const string OrderValidator = """
        [Validator(PathNaming = PathNaming.Proto)]
        public sealed partial class LineValidator : Validator<OrderLine>
        {
            static void Rules(RuleSet<OrderLine> r) => r.RuleFor(x => x.Sku).NotEmpty();
        }

        [Validator(PathNaming = PathNaming.Proto)]
        public sealed partial class OrderValidator : Validator<Order>
        {
            static void Rules(RuleSet<Order> r)
            {
                r.RuleFor(x => x.CustomerNote).NotNull();
                r.RuleFor(x => x.Priority).Null();
                r.RuleForEach(x => x.Lines).SetValidator<LineValidator>();
                r.RuleForEach(x => x.Labels).Must(l => l.Value.Length < 10);
                r.RuleForEachValue(x => x.LinesBySku).SetValidator<LineValidator>();
                r.OneOf(x => x.PaymentCase)
                    .When(Order.PaymentOneofCase.Card, p => p.RuleFor(x => x.Card.CardNumber).NotEmpty())
                    .Otherwise(p => p.RuleFor(x => x.VoucherCode).NotEmpty());
            }
        }
        """;

    [Fact]
    public void Emits_protobuf_aware_validators()
    {
        (GeneratorDriver driver, Compilation output) = ProtoHarness.Generate(OrderValidator);

        output.GetDiagnostics(TestContext.Current.CancellationToken)
            .Where(d => d.Severity == DiagnosticSeverity.Error)
            .Select(d => d.ToString())
            .Should().BeEmpty();
        Snapshot.Match(driver);
    }

    [Fact]
    public void Lowers_presence_repeated_map_and_oneof()
    {
        ParserHarness.Result result = ProtoHarness.Run(OrderValidator);

        result.AssertNoDiagnostics();
        ValidatorModel model = result.Validator("Sample.OrderValidator");
        RuleNodeModel[] nodes = [.. model.Nodes.AsImmutableArray()];
        nodes[0].Chain!.Rules.AsImmutableArray()[0].FailureCondition.Should().Be("!__instance.HasCustomerNote");
        nodes[1].Chain!.Rules.AsImmutableArray()[0].FailureCondition.Should().Be("__instance.HasPriority");
        nodes[2].Chain!.CollectionKind.Should().Be(CollectionKind.Repeated);
        nodes[3].Chain!.CollectionKind.Should().Be(CollectionKind.MapEntries);
        nodes[4].Chain!.CollectionKind.Should().Be(CollectionKind.MapValues);
        nodes[5].Condition.Should().Be("__instance.PaymentCase == global::Iodine.Validation.Tests.Protos.Order.PaymentOneofCase.Card");
        nodes[6].Condition.Should().Be("!(__instance.PaymentCase is global::Iodine.Validation.Tests.Protos.Order.PaymentOneofCase.Card)");
        nodes.Select(n => n.Chain?.Path ?? n.Children.AsImmutableArray()[0].Chain!.Path)
            .Should().Equal(["customer_note", "priority", "lines", "labels", "lines_by_sku", "card.card_number", "voucher_code"]);
    }

    [Theory]
    [InlineData("Proto", true, "display_name", "shipping_address.postal_code", "payment")]
    [InlineData("ProtoJson", true, "title", "shippingAddress.postalCode", "payment")]
    [InlineData("Proto", false, "display_name", "shipping_address.postal_code", "payment")]
    [InlineData("ProtoJson", false, "displayName", "shippingAddress.postalCode", "payment")]
    [InlineData("Member", true, "DisplayName", "ShippingAddress.PostalCode", "PaymentCase")]
    public void Path_naming_reads_descriptors_or_derives_names(string naming, bool protosAsSource, string displayName, string postalCode, string payment)
    {
        ParserHarness.Result result = ProtoHarness.Run(
            "[Validator(PathNaming = PathNaming." + naming + ")] public sealed partial class V : Validator<Order> { static void Rules(RuleSet<Order> r) { "
            + "r.RuleFor(x => x.DisplayName).NotEmpty(); r.RuleFor(x => x.ShippingAddress.PostalCode).NotEmpty(); r.RuleFor(x => x.PaymentCase).IsInEnum(); } }",
            protosAsSource);

        result.AssertNoDiagnostics();
        result.Nodes.Select(n => n.Chain!.Path).Should().Equal([displayName, postalCode, payment]);
    }

    [Fact]
    public void Nested_messages_resolve_through_their_parent_descriptor()
    {
        ParserHarness.Result result = ProtoHarness.Run(
            "[Validator(PathNaming = PathNaming.ProtoJson)] public sealed partial class V : Validator<Order.Types.Note> { static void Rules(RuleSet<Order.Types.Note> r) => r.RuleFor(x => x.NoteText).NotEmpty(); }");

        result.AssertNoDiagnostics();
        result.Chain().Path.Should().Be("noteText");
    }

    [Fact]
    public void Proto_messages_are_not_reported_as_mutable()
    {
        ParserHarness.Result result = ProtoHarness.Run(
            "[Validator] public sealed partial class V : Validator<Card> { static void Rules(RuleSet<Card> r) => r.RuleFor(x => x.CardNumber).NotEmpty(); }");

        result.WithId("IODINE0007").Should().BeEmpty();
    }

    [Fact]
    public void IODINE0160_oneof_without_every_case()
    {
        ParserHarness.Result result = ProtoHarness.Run(
            "[Validator] public sealed partial class V : Validator<Order> { static void Rules(RuleSet<Order> r) => r.OneOf(x => x.PaymentCase).When(Order.PaymentOneofCase.Card, p => p.RuleFor(x => x.Card).NotNull()); }");

        Diagnostic diagnostic = result.AssertSingle("IODINE0160", "OneOf");
        diagnostic.Severity.Should().Be(DiagnosticSeverity.Warning);
        diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture).Should().Contain("BankTransfer, VoucherCode").And.NotContain("None");
    }

    [Fact]
    public void IODINE0160_requires_every_member_of_a_plain_enum()
    {
        ParserHarness.Result result = ProtoHarness.Run(
            "[Validator] public sealed partial class V : Validator<Order> { static void Rules(RuleSet<Order> r) => r.OneOf(x => x.Status).When(OrderStatus.Pending, s => s.RuleFor(x => x.OrderId).NotEmpty()); }");

        result.AssertSingle("IODINE0160", "OneOf").GetMessage(System.Globalization.CultureInfo.InvariantCulture).Should().Contain("Unspecified, Shipped");
    }

    [Fact]
    public void IODINE0161_case_handled_twice()
    {
        ParserHarness.Result result = ProtoHarness.Run(
            "[Validator] public sealed partial class V : Validator<Order> { static void Rules(RuleSet<Order> r) => r.OneOf(x => x.PaymentCase).When(Order.PaymentOneofCase.Card, p => { }).When(Order.PaymentOneofCase.Card, p => { }).Otherwise(p => { }); }");

        result.AssertSingle("IODINE0161", "Order.PaymentOneofCase.Card");
    }

    [Fact]
    public void IODINE0162_not_null_on_field_without_presence()
    {
        ParserHarness.Result result = ProtoHarness.Run(
            "[Validator] public sealed partial class V : Validator<Order> { static void Rules(RuleSet<Order> r) { r.RuleFor(x => x.OrderId).NotNull(); r.RuleFor(x => x.Lines).NotNull(); r.RuleFor(x => x.ShippingAddress).NotNull(); r.RuleFor(x => x.CouponCode).NotNull(); } }");

        result.WithId("IODINE0162").Select(d => d.GetMessage(System.Globalization.CultureInfo.InvariantCulture).Split(' ')[0])
            .Should().Equal(["'OrderId'", "'Lines'"]);
        result.WithId("IODINE0162").Should().AllSatisfy(d => d.Severity.Should().Be(DiagnosticSeverity.Warning));
    }

    [Fact]
    public void IODINE0163_case_must_be_a_constant_member()
    {
        ParserHarness.Result result = ProtoHarness.Run(
            "[Validator] public sealed partial class V : Validator<Order> { static readonly Order.PaymentOneofCase Card = Order.PaymentOneofCase.Card; static void Rules(RuleSet<Order> r) => r.OneOf(x => x.PaymentCase).When(Card, p => { }).Otherwise(p => { }); }");

        result.AssertSingle("IODINE0163", "Card");
    }

    [Fact]
    public void IODINE0164_otherwise_must_be_last()
    {
        ParserHarness.Result result = ProtoHarness.Run(
            "[Validator] public sealed partial class V : Validator<Order> { static void Rules(RuleSet<Order> r) => r.OneOf(x => x.PaymentCase).Otherwise(p => { }).When(Order.PaymentOneofCase.Card, p => { }); }");

        result.AssertSingle("IODINE0164", "When");
    }

    [Fact]
    public void OneOf_selector_must_select_an_enum_member()
    {
        ParserHarness.Result result = ProtoHarness.Run(
            "[Validator] public sealed partial class V : Validator<Order> { static void Rules(RuleSet<Order> r) => r.OneOf(x => Order.PaymentOneofCase.Card).Otherwise(p => { }); }");

        result.AssertSingle("IODINE0020", "x => Order.PaymentOneofCase.Card");
    }

    [Theory]
    [InlineData("OrderId", "order_id")]
    [InlineData("AddressLine1", "address_line1")]
    [InlineData("Sha256Hash", "sha256_hash")]
    [InlineData("Id", "id")]
    public void Derived_field_names_reverse_protoc_naming(string property, string field) =>
        ProtoNames.DerivedFieldName(property).Should().Be(field);

    [Theory]
    [InlineData("order_id", "orderId")]
    [InlineData("address_line1", "addressLine1")]
    [InlineData("id", "id")]
    public void Default_json_names_follow_protobuf(string field, string json) =>
        ProtoNames.DefaultJsonName(field).Should().Be(json);

    [Theory]
    [InlineData(new byte[] { 0x22, 0x05, 0x12 })]
    [InlineData(new byte[] { 0x22, 0x02, 0x12, 0x7F })]
    [InlineData(new byte[] { 0x80 })]
    [InlineData(new byte[] { 0x23 })]
    public void Malformed_descriptors_are_ignored(byte[] file)
    {
        byte[]? message = DescriptorReader.MessageType(file, 0);

        (message is null || DescriptorReader.Fields(message) is null).Should().BeTrue();
    }
}
