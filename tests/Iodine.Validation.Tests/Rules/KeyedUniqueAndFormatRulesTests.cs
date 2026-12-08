using System.Collections.ObjectModel;

namespace Iodine.Validation.Tests.Rules;

public class KeyedUniqueAndFormatRulesTests
{
    private static readonly Item[] s_items = [new("a", 1), new("b", 1), new("c", 2)];
    private static readonly List<Item> s_list = [new("a", 1), new("b", 2)];
    private static readonly Func<Item, string> s_sku = static i => i.Sku;
    private static bool s_sink;

    [Fact]
    public void Unique_with_a_key_selector_compares_keys_in_every_collection_shape()
    {
        CollectionRules.Unique(s_items, s_sku).Should().BeTrue();
        CollectionRules.Unique(s_list, s_sku).Should().BeTrue();
        CollectionRules.Unique(new Collection<Item>(s_items), s_sku).Should().BeTrue();
        CollectionRules.Unique(Echo(s_items), s_sku).Should().BeTrue();
        CollectionRules.Unique((IEnumerable<Item>?)null, s_sku).Should().BeTrue();
        CollectionRules.Unique(Array.Empty<Item>(), s_sku).Should().BeTrue();
        CollectionRules.Unique(s_items, static i => i.Group).Should().BeFalse();
        CollectionRules.Unique(new List<Item> { new("a", 1), new("a", 2) }, s_sku).Should().BeFalse();
        CollectionRules.Unique(Echo([new Item("x", 1), new Item("x", 2)]), s_sku).Should().BeFalse();
    }

    [Theory]
    [InlineData(32)]
    [InlineData(33)]
    [InlineData(100)]
    public void Unique_with_a_key_selector_handles_collections_above_and_below_the_pairwise_limit(int count)
    {
        Item[] distinct = [.. Enumerable.Range(0, count).Select(i => new Item("k" + i, i))];
        Item[] duplicated = (Item[])distinct.Clone();
        duplicated[count - 1] = new Item("k0", -1);

        CollectionRules.Unique(distinct, s_sku).Should().BeTrue();
        CollectionRules.Unique(new List<Item>(distinct), s_sku).Should().BeTrue();
        CollectionRules.Unique(Echo(distinct), s_sku).Should().BeTrue();
        CollectionRules.Unique(duplicated, s_sku).Should().BeFalse();
        CollectionRules.Unique(new Collection<Item>(duplicated), s_sku).Should().BeFalse();
        CollectionRules.Unique(Echo(duplicated), s_sku).Should().BeFalse();
    }

    [Fact]
    public void Unique_with_a_key_selector_rejects_a_null_selector()
    {
        Action act = () => CollectionRules.Unique(s_items, (Func<Item, string>)null!);

        act.Should().Throw<ArgumentNullException>();
    }

    [Theory]
    [InlineData("+1 (425) 555-0100", true)]
    [InlineData("425.555.0100", true)]
    [InlineData("425-555-0100 x123", true)]
    [InlineData("425-555-0100 ext. 12", true)]
    [InlineData("425-555-0100 ext 12", true)]
    [InlineData("555 0100   ", true)]
    [InlineData("call me", false)]
    [InlineData("()-.", false)]
    [InlineData("425-555-0100 x", false)]
    [InlineData("425#555", false)]
    [InlineData("", false)]
    public void Phone_matches_the_DataAnnotations_check(string value, bool expected) =>
        StringRules.Phone(value).Should().Be(expected);

    [Theory]
    [InlineData("", true)]
    [InlineData("aGVsbG8=", true)]
    [InlineData("aGVs bG8=", true)]
    [InlineData("aGVsbG8", false)]
    [InlineData("not base64!", false)]
    public void Base64String_accepts_only_Base64_text(string value, bool expected) =>
        StringRules.Base64String(value).Should().Be(expected);

    [Theory]
    [InlineData("4111111111111111", true)]
    [InlineData("4111 1111 1111 1111", true)]
    [InlineData("4111-1111-1111-1111", true)]
    [InlineData("378282246310005", true)]
    [InlineData("79927398713", true)]
    [InlineData("", true)]
    [InlineData("4111111111111112", false)]
    [InlineData("4111.1111.1111.1111", false)]
    [InlineData("4111111111111111x", false)]
    [InlineData("٤١١١١١١١١١١١١١١١", false)]
    public void CreditCard_matches_the_DataAnnotations_check(string value, bool expected)
    {
        StringRules.CreditCard(value).Should().Be(expected);
        new System.ComponentModel.DataAnnotations.CreditCardAttribute().IsValid(value).Should().Be(expected);
    }

    [Fact]
    public void Phone_Base64String_and_CreditCard_pass_null()
    {
        StringRules.Phone(null).Should().BeTrue();
        StringRules.Base64String(null).Should().BeTrue();
        StringRules.CreditCard(null).Should().BeTrue();
    }

    [Fact]
    public void Rules_do_not_allocate_on_valid_input()
    {
        var collection = new Collection<Item>(s_items);

        AllocationAssert.NoAllocations(() => s_sink = CollectionRules.Unique(s_items, s_sku));
        AllocationAssert.NoAllocations(() => s_sink = CollectionRules.Unique(s_list, s_sku));
        AllocationAssert.NoAllocations(() => s_sink = CollectionRules.Unique(collection, s_sku));
        AllocationAssert.NoAllocations(() => s_sink = CollectionRules.Unique(s_items, static i => i.Sku));
        AllocationAssert.NoAllocations(() => s_sink = StringRules.Phone("+1 (425) 555-0100 x12"));
        AllocationAssert.NoAllocations(() => s_sink = StringRules.Base64String("aGVsbG8="));
        AllocationAssert.NoAllocations(() => s_sink = StringRules.CreditCard("4111 1111 1111 1111"));
    }

    [Fact]
    public void Unique_with_a_key_selector_allocates_only_a_hash_set_for_large_collections()
    {
        Item[] large = [.. Enumerable.Range(0, 64).Select(i => new Item("k" + i, i))];

        (AllocationAssert.Measure(() => s_sink = CollectionRules.Unique(large, s_sku)) > 0).Should().BeTrue();
    }

    private static IEnumerable<T> Echo<T>(IEnumerable<T> items)
    {
        foreach (T item in items)
        {
            yield return item;
        }
    }

    private sealed record Item(string Sku, int Group);
}
