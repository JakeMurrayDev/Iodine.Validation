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

if (ProtoSample.Run() is { } protoFailure)
{
    Console.WriteLine("AOT FAILED: " + protoFailure);
    return 1;
}

Console.WriteLine("AOT OK");
return 0;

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
