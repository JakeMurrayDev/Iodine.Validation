using Iodine.Validation;
using ProtoCard = Iodine.Validation.Tests.Protos.Card;
using ProtoLine = Iodine.Validation.Tests.Protos.OrderLine;
using ProtoOrder = Iodine.Validation.Tests.Protos.Order;

internal static class ProtoSample
{
    public static string? Run()
    {
        var valid = new ProtoOrder
        {
            OrderId = "o-1",
            CustomerNote = "note",
            Lines = { new ProtoLine { Sku = "A", Quantity = 1 } },
            Labels = { { "gift", "yes" } },
            Card = new ProtoCard { CardNumber = "4111111111111111" },
        };
        var invalid = new ProtoOrder
        {
            Lines = { new ProtoLine { Sku = "", Quantity = 0 } },
            Labels = { { "gift", "far-too-long-label" } },
            Card = new ProtoCard { CardNumber = "1" },
        };

        if (!ProtoOrderValidator.Instance.Validate(valid).IsValid || ProtoOrderValidator.Instance.IsValid(invalid))
        {
            return "unexpected protobuf validity";
        }

        ValidationResult bad = ProtoOrderValidator.Instance.Validate(invalid);
        string[] expected = ["order_id", "customer_note", "lines[0].sku", "lines[0].quantity", "labels[\"gift\"]", "card.card_number"];
        string[] actual = new string[bad.Errors.Length];
        for (int i = 0; i < actual.Length; i++)
        {
            actual[i] = bad.Errors[i].Path;
        }

        return expected.AsSpan().SequenceEqual(actual) ? null : "protobuf paths were " + string.Join(", ", actual);
    }
}

[Validator(PathNaming = PathNaming.Proto)]
internal sealed partial class ProtoOrderLineValidator : Validator<ProtoLine>
{
    static void Rules(RuleSet<ProtoLine> r)
    {
        r.RuleFor(x => x.Sku).NotEmpty();
        r.RuleFor(x => x.Quantity).GreaterThan(0);
    }
}

[Validator(PathNaming = PathNaming.Proto)]
internal sealed partial class ProtoOrderValidator : Validator<ProtoOrder>
{
    static void Rules(RuleSet<ProtoOrder> r)
    {
        r.RuleFor(x => x.OrderId).NotEmpty();
        r.RuleFor(x => x.CustomerNote).NotNull();
        r.RuleForEach(x => x.Lines).SetValidator<ProtoOrderLineValidator>();
        r.RuleForEach(x => x.Labels).Must(l => l.Value.Length <= 10);
        r.OneOf(x => x.PaymentCase)
            .When(ProtoOrder.PaymentOneofCase.Card, p => p.RuleFor(x => x.Card.CardNumber).Length(16, 16))
            .Otherwise(p => p.RuleFor(x => x.VoucherCode).NotEmpty());
    }
}
