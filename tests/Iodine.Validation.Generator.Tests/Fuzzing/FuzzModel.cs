using System.Runtime.CompilerServices;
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

public abstract record FuzzPet(string? Name);

public record FuzzDog(string? Name, int Barks) : FuzzPet(Name);

public sealed record FuzzPuppy(string? Name, int Barks, int Weeks) : FuzzDog(Name, Barks);

public sealed record FuzzCat(string? Name, int Lives) : FuzzPet(Name);

public union FuzzChoice(FuzzItem, FuzzInner, int);

[Union]
public readonly struct FuzzSlot : IUnion
{
    private readonly object? _value;

    public FuzzSlot(FuzzItem item) => _value = item;

    public FuzzSlot(FuzzInner inner) => _value = inner;

    public FuzzSlot(int number) => _value = number;

    public object? Value => _value;

    public bool TryGetValue(out FuzzItem item)
    {
        item = (_value as FuzzItem)!;
        return _value is FuzzItem;
    }

    public bool TryGetValue(out int number)
    {
        number = _value is int n ? n : 0;
        return _value is int;
    }
}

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
    FuzzAccess Access,
    FuzzPet? Pet = null,
    FuzzChoice Choice = default,
    FuzzSlot? Slot = null);

public sealed record FuzzAccessModel(FuzzAccess Access);

public static class FuzzArgs
{
    public static readonly Regex Digits = new("^[0-9]+$", RegexOptions.CultureInvariant);

    public static readonly DateOnly Cutoff = new(2026, 1, 1);

    public static readonly DateOnly Later = new(2026, 1, 5);
}
