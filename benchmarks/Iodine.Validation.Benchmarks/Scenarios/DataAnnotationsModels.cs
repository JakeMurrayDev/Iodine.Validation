using System.ComponentModel.DataAnnotations;

using Microsoft.Extensions.Validation;

namespace Iodine.Validation.Benchmarks.Scenarios;

[ValidatableType]
public sealed class DaCreateUser
{
    [Required]
    [MaxLength(50)]
    public required string Name { get; init; }

    [Required]
    [EmailAddress]
    public required string Email { get; init; }

    [Required]
    [MinLength(8)]
    public required string Password { get; init; }

    [Range(18, 120)]
    public required int Age { get; init; }

    public static DaCreateUser From(CreateUser user) => new()
    {
        Name = user.Name,
        Email = user.Email,
        Password = user.Password,
        Age = user.Age,
    };
}

public sealed class DaAddress
{
    [Required]
    [MaxLength(50)]
    public required string City { get; init; }

    [RegularExpression("^[0-9]{5}$")]
    public required string? PostCode { get; init; }
}

public sealed class DaOrderLine
{
    [Required]
    [Length(3, 8)]
    public required string Sku { get; init; }

    [Range(1, int.MaxValue)]
    public required int Quantity { get; init; }
}

[ValidatableType]
public sealed class DaOrder
{
    [Required]
    public required string Customer { get; init; }

    [EmailAddress]
    public required string? Email { get; init; }

    [Range(0, 10_000)]
    public required int Total { get; init; }

    [Required]
    public required DaAddress? Shipping { get; init; }

    [MinLength(1)]
    public required List<DaOrderLine> Lines { get; init; }

    public static DaOrder From(Order order) => new()
    {
        Customer = order.Customer,
        Email = order.Email,
        Total = order.Total,
        Shipping = order.Shipping is null ? null : new DaAddress { City = order.Shipping.City, PostCode = order.Shipping.PostCode },
        Lines = order.Lines.ConvertAll(l => new DaOrderLine { Sku = l.Sku, Quantity = l.Quantity }),
    };
}
