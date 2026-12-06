using Iodine.Validation.Tests.Protos;
using Iodine.Validation.Tests.Protos.Legacy;

namespace Iodine.Validation.Tests.Protobuf;

[Validator(PathNaming = PathNaming.Proto)]
public sealed partial class ProtoAddressValidator : Validator<Address>
{
    static void Rules(RuleSet<Address> r)
    {
        r.RuleFor(x => x.City).NotEmpty();
        r.RuleFor(x => x.PostalCode).MaximumLength(8);
    }
}

[Validator(PathNaming = PathNaming.Proto)]
public sealed partial class ProtoOrderLineValidator : Validator<OrderLine>
{
    static void Rules(RuleSet<OrderLine> r)
    {
        r.RuleFor(x => x.Sku).NotEmpty();
        r.RuleFor(x => x.Quantity).GreaterThan(0);
    }
}

[Validator(PathNaming = PathNaming.Proto)]
public sealed partial class ProtoOrderValidator : Validator<Order>
{
    static void Rules(RuleSet<Order> r)
    {
        r.RuleFor(x => x.OrderId).NotEmpty();
        r.RuleFor(x => x.CustomerNote).NotNull().MaximumLength(20);
        r.RuleFor(x => x.Priority).NotNull().InclusiveBetween(1, 5);
        r.RuleFor(x => x.ShippingAddress).NotNull().SetValidator<ProtoAddressValidator>();
        r.RuleFor(x => x.Lines).NotEmpty();
        r.RuleForEach(x => x.Lines).SetValidator<ProtoOrderLineValidator>();
        r.RuleForEach(x => x.Tags).MaximumLength(5);
        r.RuleForEach(x => x.Labels).Must(l => l.Value.Length <= 10).WithCode("LabelTooLong");
        r.RuleForEachValue(x => x.LinesBySku).SetValidator<ProtoOrderLineValidator>();
        r.RuleFor(x => x.Status).IsInEnum().NotEmpty();
        r.RuleFor(x => x.CouponCode).MaximumLength(8);
        r.RuleFor(x => x.MaxItems).GreaterThan(0);
        r.RuleFor(x => x.CreatedAt).NotNull();
        r.RuleFor(x => x.ShipBy).GreaterThan(x => x.CreatedAt);
        r.RuleFor(x => x.DeliveryWindow).Must(d => d == null || d.Seconds >= 0).WithCode("NegativeWindow");
        r.RuleFor(x => x.PaymentCase).NotEqual(Order.PaymentOneofCase.None).WithCode("PaymentRequired");
        r.OneOf(x => x.PaymentCase)
            .When(Order.PaymentOneofCase.Card, p => p.RuleFor(x => x.Card.CardNumber).Length(16, 16))
            .When(Order.PaymentOneofCase.BankTransfer, p => p.RuleFor(x => x.BankTransfer.Iban).NotEmpty())
            .When(Order.PaymentOneofCase.VoucherCode, p => p.RuleFor(x => x.VoucherCode).StartsWith("V-"));
        r.RuleFor(x => x.DisplayName).MaximumLength(12);
        r.RuleForEach(x => x.Notes).Must(n => n.NoteText.Length != 0).WithCode("EmptyNote");
    }
}

[Validator(PathNaming = PathNaming.ProtoJson)]
public sealed partial class ProtoJsonOrderValidator : Validator<Order>
{
    static void Rules(RuleSet<Order> r)
    {
        r.RuleFor(x => x.DisplayName).MaximumLength(12);
        r.RuleFor(x => x.ShippingAddress.PostalCode).MaximumLength(8);
        r.RuleForEach(x => x.Lines).SetValidator<ProtoJsonOrderLineValidator>();
        r.OneOf(x => x.PaymentCase)
            .When(Order.PaymentOneofCase.Card, p => p.RuleFor(x => x.Card.CardNumber).NotEmpty())
            .Otherwise(p => p.Must(x => x.OrderId.Length != 0).WithCode("OrderIdRequired"));
    }
}

[Validator(PathNaming = PathNaming.ProtoJson)]
public sealed partial class ProtoJsonOrderLineValidator : Validator<OrderLine>
{
    static void Rules(RuleSet<OrderLine> r) => r.RuleFor(x => x.Sku).NotEmpty();
}

[Validator(PathNaming = PathNaming.Proto)]
public sealed partial class LegacyCustomerValidator : Validator<LegacyCustomer>
{
    static void Rules(RuleSet<LegacyCustomer> r)
    {
        r.RuleFor(x => x.CustomerId).NotNull();
        r.RuleFor(x => x.FullName).NotNull().NotEmpty();
        r.RuleFor(x => x.LoyaltyPoints).Null().WithSeverity(Severity.Warning);
    }
}
