using System.Text.RegularExpressions;

namespace Iodine.Validation.Benchmarks.Scenarios;

public sealed record CreateUser(string Name, string Email, string Password, int Age);

public sealed record Address(string City, string? PostCode);

public sealed record OrderLine(string Sku, int Quantity);

public sealed record Order(string Customer, string? Email, int Total, Address? Shipping, List<OrderLine> Lines);

public static partial class Patterns
{
    [GeneratedRegex("^[0-9]{5}$")]
    public static partial Regex PostCode();
}

public static class Inputs
{
    public const int InvalidUserErrorCount = 4;

    public const int InvalidOrderErrorCount = 7;

    public static CreateUser ValidUser() => new("Ada Lovelace", "ada@example.com", "correct-horse", 36);

    public static CreateUser InvalidUser() => new("", "nope", "short", 10);

    public static Order ValidOrder() => new(
        "Ada",
        "ada@example.com",
        100,
        new Address("London", "12345"),
        [
            new OrderLine("ABC123", 2),
            new OrderLine("XYZ", 1),
            new OrderLine("SKU-0001", 5),
            new OrderLine("QWERTY", 3),
            new OrderLine("ZZZ999", 4),
        ]);

    public static Order InvalidOrder() => new(
        "",
        "nope",
        20_000,
        new Address("", "ABC"),
        [
            new OrderLine("ABC123", 2),
            new OrderLine("XYZ", 1),
            new OrderLine("AB", 0),
            new OrderLine("QWERTY", 3),
            new OrderLine("ZZZ999", 4),
        ]);
}
