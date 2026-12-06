namespace Iodine.Validation.Tests.EndToEnd;

public sealed record Inventory(Dictionary<string, int> Stock, IReadOnlyDictionary<int, Address>? Warehouses);

[Validator]
public sealed partial class InventoryValidator : Validator<Inventory>
{
    static void Rules(RuleSet<Inventory> r)
    {
        r.RuleForEachValue(x => x.Stock).GreaterThanOrEqual(0);
        r.RuleForEachValue(x => x.Warehouses).SetValidator<AddressValidator>();
    }
}

public class DictionaryValueTests
{
    [Fact]
    public void Values_are_validated_with_key_paths()
    {
        var inventory = new Inventory(
            new Dictionary<string, int> { ["apples"] = 3, ["pears"] = -1 },
            new Dictionary<int, Address> { [7] = new Address("", "12345") });

        ValidationResult result = InventoryValidator.Instance.Validate(inventory);

        result.Errors.ToArray().Select(e => e.Path + ":" + e.Code).Should().Equal(["Stock[\"pears\"]:GreaterThanOrEqual", "Warehouses[7].City:NotEmpty"]);
        InventoryValidator.Instance.IsValid(inventory).Should().BeFalse();
    }

    [Fact]
    public void Valid_dictionary_values_allocate_nothing()
    {
        var inventory = new Inventory(new Dictionary<string, int> { ["apples"] = 3 }, null);

        InventoryValidator.Instance.Validate(inventory).IsValid.Should().BeTrue();
        AllocationAssert.NoAllocations(() => InventoryValidator.Instance.Validate(inventory));
        AllocationAssert.NoAllocations(() => InventoryValidator.Instance.IsValid(inventory));
    }
}
