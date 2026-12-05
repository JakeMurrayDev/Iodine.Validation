using System.Text.RegularExpressions;

namespace Iodine.Validation.Generator.Tests.Fuzzing;

public enum FuzzColor
{
    Red,
    Green,
    Blue,
}

[Flags]
public enum FuzzAccess
{
    None = 0,
    Read = 1,
    Write = 2,
}

public sealed record FuzzInner(string? Code, int Level);

public sealed record FuzzItem(string? Name, int Quantity);

public sealed record FuzzModel(
    string? Name,
    string? Alias,
    int Count,
    int Limit,
    int? Bonus,
    decimal Price,
    decimal Cost,
    DateOnly Start,
    DateOnly End,
    FuzzColor Color,
    FuzzInner? Inner,
    List<FuzzItem> Items,
    string[] Tags,
    FuzzColor? Shade,
    decimal? Discount,
    DateOnly? Due,
    IReadOnlyList<FuzzItem> Parts,
    IEnumerable<string> Labels,
    FuzzAccess Access);

public sealed record FuzzAccessModel(FuzzAccess Access);

public static class FuzzArgs
{
    public static readonly Regex Digits = new("^[0-9]+$", RegexOptions.CultureInvariant);

    public static readonly DateOnly Cutoff = new(2026, 1, 1);

    public static readonly DateOnly Later = new(2026, 1, 5);
}
