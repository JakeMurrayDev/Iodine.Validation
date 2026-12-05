namespace Iodine.Validation.Benchmarks.Scenarios;

[Validator]
public sealed partial class CreateUserValidator : Validator<CreateUser>
{
    static void Rules(RuleSet<CreateUser> r)
    {
        r.RuleFor(x => x.Name).NotEmpty().MaximumLength(50);
        r.RuleFor(x => x.Email).NotEmpty().EmailAddress();
        r.RuleFor(x => x.Password).NotEmpty().MinimumLength(8);
        r.RuleFor(x => x.Age).InclusiveBetween(18, 120);
    }
}

[Validator]
public sealed partial class AddressValidator : Validator<Address>
{
    static void Rules(RuleSet<Address> r)
    {
        r.RuleFor(x => x.City).NotEmpty().MaximumLength(50);
        r.RuleFor(x => x.PostCode).Matches(Patterns.PostCode());
    }
}

[Validator]
public sealed partial class OrderLineValidator : Validator<OrderLine>
{
    static void Rules(RuleSet<OrderLine> r)
    {
        r.RuleFor(x => x.Sku).NotEmpty().Length(3, 8);
        r.RuleFor(x => x.Quantity).GreaterThan(0);
    }
}

[Validator]
public sealed partial class OrderValidator : Validator<Order>
{
    static void Rules(RuleSet<Order> r)
    {
        r.RuleFor(x => x.Customer).NotEmpty();
        r.RuleFor(x => x.Email).EmailAddress();
        r.RuleFor(x => x.Total).InclusiveBetween(0, 10_000);
        r.RuleFor(x => x.Shipping).NotNull().SetValidator<AddressValidator>();
        r.RuleFor(x => x.Lines).MinCount(1);
        r.RuleForEach(x => x.Lines).SetValidator<OrderLineValidator>();
    }
}
