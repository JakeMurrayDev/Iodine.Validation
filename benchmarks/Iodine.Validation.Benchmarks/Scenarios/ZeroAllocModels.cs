using ZeroAlloc.Validation;

namespace Iodine.Validation.Benchmarks.Scenarios;

[Validate]
public sealed class ZaCreateUser
{
    [StopOnFirstFailure]
    [NotEmpty]
    [MaxLength(50)]
    public required string Name { get; init; }

    [StopOnFirstFailure]
    [NotEmpty]
    [EmailAddress]
    public required string Email { get; init; }

    [StopOnFirstFailure]
    [NotEmpty]
    [MinLength(8)]
    public required string Password { get; init; }

    [InclusiveBetween(18, 120)]
    public required int Age { get; init; }

    public static ZaCreateUser From(CreateUser user) => new()
    {
        Name = user.Name,
        Email = user.Email,
        Password = user.Password,
        Age = user.Age,
    };
}

[Validate]
public sealed class ZaAddress
{
    [StopOnFirstFailure]
    [NotEmpty]
    [MaxLength(50)]
    public required string City { get; init; }

    [Matches("^[0-9]{5}$")]
    public required string? PostCode { get; init; }
}

[Validate]
public sealed class ZaOrderLine
{
    [StopOnFirstFailure]
    [NotEmpty]
    [Length(3, 8)]
    public required string Sku { get; init; }

    [GreaterThan(0)]
    public required int Quantity { get; init; }
}

[Validate]
public sealed class ZaOrder
{
    [NotEmpty]
    public required string Customer { get; init; }

    [EmailAddress]
    public required string? Email { get; init; }

    [InclusiveBetween(0, 10_000)]
    public required int Total { get; init; }

    [NotNull]
    public required ZaAddress? Shipping { get; init; }

    [MinLength(1)]
    public required List<ZaOrderLine> Lines { get; init; }

    public static ZaOrder From(Order order) => new()
    {
        Customer = order.Customer,
        Email = order.Email,
        Total = order.Total,
        Shipping = order.Shipping is null ? null : new ZaAddress { City = order.Shipping.City, PostCode = order.Shipping.PostCode },
        Lines = order.Lines.ConvertAll(l => new ZaOrderLine { Sku = l.Sku, Quantity = l.Quantity }),
    };
}
