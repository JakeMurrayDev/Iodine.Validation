using FluentValidation;

namespace Iodine.Validation.Benchmarks.Scenarios;

public sealed class FluentCreateUserValidator : AbstractValidator<CreateUser>
{
    public FluentCreateUserValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;
        RuleFor(x => x.Name).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Password).NotEmpty().MinimumLength(8);
        RuleFor(x => x.Age).InclusiveBetween(18, 120);
    }

    public static FluentCreateUserValidator Instance { get; } = new();
}

public sealed class FluentAddressValidator : AbstractValidator<Address>
{
    public FluentAddressValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;
        RuleFor(x => x.City).NotEmpty().MaximumLength(50);
        RuleFor(x => x.PostCode).Matches(Patterns.PostCode());
    }
}

public sealed class FluentOrderLineValidator : AbstractValidator<OrderLine>
{
    public FluentOrderLineValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;
        RuleFor(x => x.Sku).NotEmpty().Length(3, 8);
        RuleFor(x => x.Quantity).GreaterThan(0);
    }
}

public sealed class FluentOrderValidator : AbstractValidator<Order>
{
    public FluentOrderValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;
        RuleFor(x => x.Customer).NotEmpty();
        RuleFor(x => x.Email).EmailAddress();
        RuleFor(x => x.Total).InclusiveBetween(0, 10_000);
        RuleFor(x => x.Shipping!).NotNull().SetValidator(new FluentAddressValidator());
        RuleFor(x => x.Lines).NotEmpty();
        RuleForEach(x => x.Lines).SetValidator(new FluentOrderLineValidator());
    }

    public static FluentOrderValidator Instance { get; } = new();
}
