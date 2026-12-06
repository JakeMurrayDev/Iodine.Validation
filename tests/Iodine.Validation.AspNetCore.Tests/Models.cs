using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Iodine.Validation.AspNetCore.Tests;

public sealed record Address(string City, string? PostCode);

public sealed record OrderLine(string Sku, int Quantity);

public sealed record Order(string Customer, Address Shipping, List<OrderLine> Lines, string? Note);

public sealed record Signup(string UserName, [property: JsonPropertyName("e_mail")] string Email);

public readonly record struct Point(int X, int Y);

public sealed record Basket(string Sku);

public sealed class Contact
{
    [Required]
    [StringLength(5)]
    public string? Name { get; set; }
}

public sealed class SkuCatalog
{
    private static int s_created;

    public SkuCatalog() => Interlocked.Increment(ref s_created);

    public static int Created => Volatile.Read(ref s_created);
}

[Validator]
public sealed partial class AddressValidator : Validator<Address>
{
    static void Rules(RuleSet<Address> r)
    {
        r.RuleFor(x => x.City).NotEmpty();
        r.RuleFor(x => x.PostCode).MaximumLength(5).WithSeverity(Severity.Warning).WithMessage("Post code looks too long.");
    }
}

[Validator]
public sealed partial class OrderLineValidator : Validator<OrderLine>
{
    static void Rules(RuleSet<OrderLine> r)
    {
        r.RuleFor(x => x.Sku).NotEmpty();
        r.RuleFor(x => x.Quantity).GreaterThan(0);
    }
}

[Validator]
public sealed partial class OrderValidator : Validator<Order>
{
    static void Rules(RuleSet<Order> r)
    {
        r.RuleFor(x => x.Customer).NotEmpty().WithMessage("Customer is required.");
        r.RuleFor(x => x.Shipping).NotNull().SetValidator<AddressValidator>();
        r.RuleForEach(x => x.Lines).SetValidator<OrderLineValidator>();
        r.RuleFor(x => x.Note).MaximumLength(10).WithSeverity(Severity.Info).WithMessage("Note is long.");
        r.Must(x => x.Lines.Count < 3).WithMessage("Too many lines.");
    }
}

[Validator(PathNaming = PathNaming.Json)]
public sealed partial class SignupValidator : Validator<Signup>
{
    static void Rules(RuleSet<Signup> r)
    {
        r.RuleFor(x => x.UserName).NotEmpty();
        r.RuleFor(x => x.Email).NotEmpty();
    }
}

[Validator]
public sealed partial class PointValidator : Validator<Point>
{
    static void Rules(RuleSet<Point> r) => r.RuleFor(x => x.X).GreaterThanOrEqual(0);
}

[Validator(Lifetime = ValidatorLifetime.Scoped)]
public sealed partial class BasketValidator(SkuCatalog catalog) : Validator<Basket>
{
    static void Rules(RuleSet<Basket> r) => r.RuleFor(x => x.Sku).NotEmpty().WithMessage("SKU is required.");

    public SkuCatalog Catalog => catalog;
}

public sealed record Registration(string UserName, string Email);

public static class UserDirectory
{
    public static async ValueTask<bool> IsFree(string? userName, CancellationToken cancellationToken)
    {
        await Task.Yield();
        cancellationToken.ThrowIfCancellationRequested();
        return userName != "taken";
    }
}

[Validator]
public sealed partial class RegistrationValidator : Validator<Registration>
{
    static void Rules(RuleSet<Registration> r)
    {
        r.RuleFor(x => x.UserName).NotEmpty().MustAsync(UserDirectory.IsFree).WithMessage("User name is taken.");
        r.RuleFor(x => x.Email).EmailAddress();
    }
}
