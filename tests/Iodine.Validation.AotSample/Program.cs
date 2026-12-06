using System.Text.RegularExpressions;
using Iodine.Validation;

var validator = OrderValidator.Instance;

var valid = new Order("ABC-1234", 3, new Address("London", "12345"), [new OrderLine("SKU1", 1)], OrderStatus.Open);
var invalid = new Order("", 0, new Address("", "x"), [new OrderLine("", 0)], (OrderStatus)9);

ValidationResult ok = validator.Validate(valid);
ValidationResult bad = validator.Validate(invalid);

if (!ok.IsValid || !validator.IsValid(valid) || bad.IsValid || validator.IsValid(invalid))
{
    Console.WriteLine("AOT FAILED: unexpected validity");
    return 1;
}

foreach ((string path, string[] messages) in bad.ToDictionary())
{
    Console.WriteLine(path + ": " + string.Join(" | ", messages));
}

string[] expected = ["Sku", "Quantity", "Shipping.City", "Shipping.PostCode", "Lines[0].Sku", "Lines[0].Quantity", "Status"];
string[] actual = new string[bad.Errors.Length];
for (int i = 0; i < actual.Length; i++)
{
    actual[i] = bad.Errors[i].Path;
}

if (!expected.AsSpan().SequenceEqual(actual))
{
    Console.WriteLine("AOT FAILED: paths were " + string.Join(", ", actual));
    return 1;
}

if (!DataAnnotationsSample.Run())
{
    return 1;
}

string[] caseIssues =
[
    .. PaymentValidator.Instance.Validate(new Card("1")).Errors.ToArray().Select(static e => e.Path),
    .. PaymentValidator.Instance.Validate(new Cash(-1)).Errors.ToArray().Select(static e => e.Path),
    .. ShipmentValidator.Instance.Validate(new Shipment(new Courier(""), new Cash(5))).Errors.ToArray().Select(static e => e.Path),
];
string[] expectedCaseIssues = ["Number", "Amount", "Carrier.Name"];
if (!expectedCaseIssues.AsSpan().SequenceEqual(caseIssues)
    || !PaymentValidator.Instance.IsValid(new Cash(5))
    || !ShipmentValidator.Instance.IsValid(new Shipment(new Pickup(), new Card("1234"))))
{
    Console.WriteLine("AOT FAILED: case paths were " + string.Join(", ", caseIssues));
    return 1;
}

if (ProtoSample.Run() is { } protoFailure)
{
    Console.WriteLine("AOT FAILED: " + protoFailure);
    return 1;
}

var checkout = CheckoutValidator.Instance;
ValidationResult checkoutOk = await checkout.ValidateAsync(new Checkout("ada@example.com", ["SKU1", "SKU2"], valid));
ValidationResult checkoutBad = await checkout.ValidateAsync(new Checkout(Inventory.Taken, ["SKU1", "missing", "SKU3"], valid));
IAsyncValidator<Order> orders = validator;
ValidationResult viaInterface = await orders.ValidateAsync(invalid);

string[] checkoutPaths = new string[checkoutBad.Errors.Length];
for (int i = 0; i < checkoutPaths.Length; i++)
{
    checkoutPaths[i] = checkoutBad.Errors[i].Path;
}

if (!checkoutOk.IsValid || !await checkout.IsValidAsync(new Checkout("ada@example.com", [], valid)) || viaInterface.Errors.Length != expected.Length
    || !checkoutPaths.AsSpan().SequenceEqual(["Email", "Skus[1]"]))
{
    Console.WriteLine("AOT FAILED: async paths were " + string.Join(", ", checkoutPaths));
    return 1;
}

Console.WriteLine("AOT OK");
return 0;

internal static class Inventory
{
    public const string Taken = "taken@example.com";

    [Rule(Message = "{DisplayName} is already registered.")]
    public static ValueTask<bool> EmailIsFree(string? email, CancellationToken cancellationToken) => new(email != Taken);

    [Rule(Message = "{DisplayName} doesn't exist.")]
    public static async ValueTask<bool> SkuExists(string? sku, CancellationToken cancellationToken)
    {
        await Task.Yield();
        return sku != "missing";
    }
}

internal sealed record Checkout(string Email, List<string> Skus, Order Order);

[Validator]
internal sealed partial class CheckoutValidator : Validator<Checkout>
{
    static void Rules(RuleSet<Checkout> r)
    {
        r.RuleFor(x => x.Order).SetValidator<OrderValidator>();
        r.Parallel(p =>
        {
            p.RuleFor(x => x.Email).NotEmpty().EmailIsFree();
            p.RuleForEach(x => x.Skus).SkuExists().InParallel(2);
        });
    }
}

internal enum OrderStatus
{
    Open,
    Closed,
}

internal sealed record Address(string City, string PostCode);

internal sealed record OrderLine(string Sku, int Quantity);

internal sealed record Order(string Sku, int Quantity, Address Shipping, List<OrderLine> Lines, OrderStatus Status);

[Validator]
internal sealed partial class AddressValidator : Validator<Address>
{
    static void Rules(RuleSet<Address> r)
    {
        r.RuleFor(x => x.City).NotEmpty();
        r.RuleFor(x => x.PostCode).Matches(PostCode());
    }

    [GeneratedRegex("^[0-9]{5}$")]
    private static partial Regex PostCode();
}

[Validator]
internal sealed partial class OrderLineValidator : Validator<OrderLine>
{
    static void Rules(RuleSet<OrderLine> r)
    {
        r.RuleFor(x => x.Sku).NotEmpty();
        r.RuleFor(x => x.Quantity).GreaterThan(0);
    }
}

[Validator]
internal sealed partial class OrderValidator : Validator<Order>
{
    static void Rules(RuleSet<Order> r)
    {
        r.RuleFor(x => x.Sku).NotEmpty().MaximumLength(20);
        r.RuleFor(x => x.Quantity).InclusiveBetween(1, 100);
        r.RuleFor(x => x.Shipping).NotNull().SetValidator<AddressValidator>();
        r.RuleForEach(x => x.Lines).SetValidator<OrderLineValidator>();
        r.RuleFor(x => x.Status).IsInEnum();
    }
}

internal sealed record Card(string Number);

internal readonly record struct Cash(decimal Amount);

internal union Payment(Card, Cash);

internal abstract record Carrier;

internal sealed record Courier(string Name) : Carrier;

internal sealed record Pickup : Carrier;

internal sealed record Shipment(Carrier Carrier, Payment Payment);

[Validator]
internal sealed partial class PaymentValidator : Validator<Payment>
{
    static void Rules(RuleSet<Payment> r)
    {
        r.Case<Card>(c => c.RuleFor(x => x.Number).Length(4, 4));
        r.Case<Cash>(c => c.RuleFor(x => x.Amount).GreaterThan(0m));
    }
}

[Validator]
internal sealed partial class ShipmentValidator : Validator<Shipment>
{
    static void Rules(RuleSet<Shipment> r)
    {
        r.RuleFor(x => x.Carrier).NotNull().Case<Courier>(c => c.RuleFor(x => x.Name).NotEmpty());
        r.RuleFor(x => x.Payment).SetValidator<PaymentValidator>();
    }
}
