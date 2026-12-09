namespace Iodine.Validation.Benchmarks.Scenarios;

public sealed record CustomerAccount(
    string FirstName,
    string LastName,
    string Email,
    string Phone,
    string Password,
    string CountryCode,
    string PostalCode,
    int Age,
    string CardNumber,
    decimal CreditLimit);

[Validator]
public sealed partial class CustomerAccountValidator : Validator<CustomerAccount>
{
    static void Rules(RuleSet<CustomerAccount> r)
    {
        r.RuleFor(x => x.FirstName).NotEmpty().MaximumLength(50);
        r.RuleFor(x => x.LastName).NotEmpty().MaximumLength(50);
        r.RuleFor(x => x.Email).NotEmpty().EmailAddress();
        r.RuleFor(x => x.Phone).NotEmpty().Phone();
        r.RuleFor(x => x.Password).NotEmpty().MinimumLength(8);
        r.RuleFor(x => x.CountryCode).NotEmpty().In("US", "GB", "CA", "DE", "FR", "AU");
        r.RuleFor(x => x.PostalCode).NotEmpty().Matches(Patterns.PostCode());
        r.RuleFor(x => x.Age).InclusiveBetween(18, 120);
        r.RuleFor(x => x.CardNumber).NotEmpty().CreditCard();
        r.RuleFor(x => x.CreditLimit).GreaterThan(0m).PrecisionScale(10, 2, false);
    }
}

public static class OptimizationInputs
{
    public const int SingleFailureErrorCount = 1;
    public const int MultiFailureErrorCount = 10;
    public const int NestedCollectionErrorCount = 15;

    public static Order ValidGraph() => Inputs.ValidOrder();

    public static CustomerAccount SingleFailureAccount() => new(
        "Ada",
        "Lovelace",
        "not-an-email",
        "+44 (20) 7946-0000",
        "correct-horse",
        "GB",
        "12345",
        36,
        "4111 1111 1111 1111",
        5000.00m);

    public static CustomerAccount MultiFailureAccount() => new(
        "",
        "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
        "not-an-email",
        "not-a-phone",
        "short",
        "XX",
        "ABCDE",
        12,
        "4111 1111 1111 1112",
        123456789.123m);

    public static Order InvalidNestedOrder() => new(
        "",
        "nope",
        -5,
        new Address("", "bad"),
        [
            new OrderLine("", 0),
            new OrderLine("X", -1),
            new OrderLine("", 0),
            new OrderLine("TOOLONG99", 0),
            new OrderLine("", -3),
        ]);
}
