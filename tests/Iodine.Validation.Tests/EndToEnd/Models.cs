using System.Text.RegularExpressions;

namespace Iodine.Validation.Tests.EndToEnd;

public enum OrderStatus
{
    Open,
    Shipped,
    Closed,
}

public sealed record Address(string City, string? PostCode);

public sealed record OrderLine(string Sku, int Quantity);

public sealed record Order(
    string Customer,
    string? Email,
    int Total,
    OrderStatus Status,
    bool IsCompany,
    string? VatNumber,
    Address? Shipping,
    List<OrderLine> Lines,
    string[] Tags,
    DateOnly Start,
    DateOnly End);

[Validator]
public sealed partial class AddressValidator : Validator<Address>
{
    static void Rules(RuleSet<Address> r)
    {
        r.RuleFor(x => x.City).NotEmpty().MaximumLength(50);
        r.RuleFor(x => x.PostCode).Matches(PostCodePattern()).WithSeverity(Severity.Warning);
    }

    [GeneratedRegex("^[0-9]{5}$")]
    private static partial Regex PostCodePattern();
}

[Validator]
public sealed partial class OrderLineValidator : Validator<OrderLine>
{
    static void Rules(RuleSet<OrderLine> r)
    {
        r.RuleFor(x => x.Sku).NotEmpty().Length(3, 8);
        r.RuleFor(x => x.Quantity).GreaterThan(0);
        r.RuleSet(Sets.Bulk, r => r.RuleFor(x => x.Quantity).GreaterThanOrEqual(100));
    }
}

[Validator]
public sealed partial class OrderValidator : Validator<Order>
{
    static void Rules(RuleSet<Order> r)
    {
        r.RuleFor(x => x.Customer).NotEmpty().WithName("Customer name");
        r.RuleFor(x => x.Email).EmailAddress().IncludeValue();
        r.RuleFor(x => x.Total).InclusiveBetween(0, 10_000).Must(t => t % 2 == 0).WithCode("Even");
        r.RuleFor(x => x.Status).IsInEnum();
        r.RuleFor(x => x.VatNumber).When(x => x.IsCompany).NotEmpty();
        r.RuleFor(x => x.Shipping).NotNull().SetValidator<AddressValidator>();
        r.RuleForEach(x => x.Lines).SetValidator<OrderLineValidator>();
        r.RuleFor(x => x.Lines).MinCount(1);
        r.RuleForEach(x => x.Tags).NotEmpty().MaximumLength(10);
        r.RuleFor(x => x.End).GreaterThan(x => x.Start);
        r.Must(x => x.Lines.Count < 100).WithMessage("Too many lines.");
        r.RuleSet(Sets.Bulk, r => r.RuleFor(x => x.Total).GreaterThan(1000));
    }
}
