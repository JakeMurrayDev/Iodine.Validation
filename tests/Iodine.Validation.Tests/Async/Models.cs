namespace Iodine.Validation.Tests.Async;

public sealed record Location(string? City, string? PostCode);

public sealed record Signup(string? Email, string? Name, string? Vat, Location? Location, List<string> Skus, int Age);

public static class Registry
{
    public const string Taken = "taken@example.com";

    [Rule(Message = "{DisplayName} is already registered.")]
    public static ValueTask<bool> EmailIsFree(string? email, CancellationToken cancellationToken) =>
        Script.Check("EmailIsFree", email != Taken, cancellationToken);

    [Rule(Code = "VatValid", Message = "{DisplayName} isn't a valid VAT number.")]
    public static ValueTask<bool> VatIsValid(string? vat, CancellationToken cancellationToken) =>
        Script.Check("VatIsValid", vat is null || vat.StartsWith("GB", StringComparison.Ordinal), cancellationToken);

    [Rule(Message = "{DisplayName} doesn't exist.")]
    public static ValueTask<bool> SkuExists(string? sku, CancellationToken cancellationToken) =>
        Script.Check("SkuExists", sku, sku != "missing", cancellationToken);

    [Rule(Message = "{DisplayName} must start with {Prefix}.")]
    public static ValueTask<bool> PostCodeExists(string? postCode, string prefix, CancellationToken cancellationToken) =>
        Script.Check("PostCodeExists", postCode is null || postCode.StartsWith(prefix, StringComparison.Ordinal), cancellationToken);
}

[Validator]
public sealed partial class LocationValidator : Validator<Location>
{
    static void Rules(RuleSet<Location> r)
    {
        r.RuleFor(x => x.City).NotEmpty();
        r.RuleFor(x => x.PostCode).NotEmpty().PostCodeExists("6");
    }
}

[Validator]
public sealed partial class SignupValidator : Validator<Signup>
{
    static void Rules(RuleSet<Signup> r)
    {
        r.RuleFor(x => x.Email).NotEmpty().EmailAddress().MustAsync(Registry.EmailIsFree);
        r.RuleFor(x => x.Name).NotEmpty();
        r.RuleFor(x => x.Vat).VatIsValid().EvenIfInvalid();
        r.RuleFor(x => x.Location).SetValidator<LocationValidator>();
        r.RuleForEach(x => x.Skus).SkuExists().InParallel(2);
        r.RuleFor(x => x.Age).GreaterThanOrEqual(18).WithSeverity(Severity.Warning);
    }
}

public sealed record Account(string? Email, string? Name);

[Validator]
public sealed partial class ParallelSignupValidator : Validator<Signup>
{
    static void Rules(RuleSet<Signup> r)
    {
        r.RuleFor(x => x.Name).NotEmpty();
        r.Parallel(p =>
        {
            p.RuleFor(x => x.Email).MustAsync(Registry.EmailIsFree);
            p.RuleFor(x => x.Vat).VatIsValid();
            p.RuleFor(x => x.Location).SetValidator<LocationValidator>();
        });
    }
}

[Validator(AsyncExecution = AsyncExecution.Parallel, StopOnFirstFailure = true)]
public sealed partial class FailFastSignupValidator : Validator<Signup>
{
    static void Rules(RuleSet<Signup> r)
    {
        r.RuleFor(x => x.Email).MustAsync(Registry.EmailIsFree);
        r.RuleFor(x => x.Vat).VatIsValid();
    }
}

[Validator]
public sealed partial class StrictLocationValidator : Validator<Location>
{
    static void Rules(RuleSet<Location> r)
    {
        r.Include<LocationValidator>();
        r.RuleFor(x => x.City).MaximumLength(5);
        r.RuleSet(Sets.Remote, s => s.RuleFor(x => x.City).MustAsync((city, ct) => Script.Check("RemoteCity", city != "Nowhere", ct)));
    }
}

[Validator(Lifetime = ValidatorLifetime.Scoped)]
public sealed partial class AccountValidator : Validator<Account>
{
    static void Rules(RuleSet<Account> r)
    {
        r.RuleFor(x => x.Name).NotEmpty();
        r.RuleFor(x => x.Email).NotEmpty().MustAsync(Registry.EmailIsFree).WithMessage("{DisplayName} is taken.");
    }
}

[Validator]
public sealed partial class SyncLocationValidator : Validator<Location>
{
    static void Rules(RuleSet<Location> r) => r.RuleFor(x => x.City).NotEmpty();
}
