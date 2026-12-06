using System.Collections.Immutable;
using System.Collections.ObjectModel;

namespace Iodine.Validation.Tests.Rules;

public class CollectionAndSetRulesTests
{
    private static readonly int[] s_numbers = [1, 2, 3, 4, 5];
    private static readonly List<string> s_names = ["a", "b", "c"];
    private static readonly int[] s_allowed = [1, 2, 3];
    private static readonly string[] s_reserved = ["admin", "root"];
    private static bool s_sink;

    [Fact]
    public void MinCount_includes_the_bound_and_passes_null()
    {
        CollectionRules.MinCount(s_numbers, 5).Should().BeTrue();
        CollectionRules.MinCount(Sequence(10), 3).Should().BeTrue();
        CollectionRules.MinCount((IEnumerable<int>?)null, 3).Should().BeTrue();
        CollectionRules.MinCount(s_numbers, 6).Should().BeFalse();
        CollectionRules.MinCount(Sequence(2), 3).Should().BeFalse();
    }

    [Fact]
    public void MaxCount_includes_the_bound_and_passes_null()
    {
        CollectionRules.MaxCount(s_numbers, 5).Should().BeTrue();
        CollectionRules.MaxCount(Sequence(3), 3).Should().BeTrue();
        CollectionRules.MaxCount((IEnumerable<int>?)null, 0).Should().BeTrue();
        CollectionRules.MaxCount(s_numbers, int.MaxValue).Should().BeTrue();
        CollectionRules.MaxCount(s_numbers, 4).Should().BeFalse();
        CollectionRules.MaxCount(Sequence(4), 3).Should().BeFalse();
    }

    [Fact]
    public void Count_includes_both_bounds_and_passes_null()
    {
        CollectionRules.Count(s_names, 1, 3).Should().BeTrue();
        CollectionRules.Count(Sequence(2), 2, 2).Should().BeTrue();
        CollectionRules.Count((IEnumerable<int>?)null, 1, 3).Should().BeTrue();
        CollectionRules.Count(s_names, 4, 10).Should().BeFalse();
        CollectionRules.Count(Sequence(4), 1, 3).Should().BeFalse();
    }

    [Fact]
    public void Unique_detects_duplicates_in_every_collection_shape()
    {
        CollectionRules.Unique(s_numbers).Should().BeTrue();
        CollectionRules.Unique(s_names).Should().BeTrue();
        CollectionRules.Unique(new Collection<int> { 1, 2 }).Should().BeTrue();
        CollectionRules.Unique(ImmutableArray.Create(1, 2)).Should().BeTrue();
        CollectionRules.Unique(Sequence(5)).Should().BeTrue();
        CollectionRules.Unique(Array.Empty<int>()).Should().BeTrue();
        CollectionRules.Unique((IEnumerable<int>?)null).Should().BeTrue();
        CollectionRules.Unique(new[] { 1, 2, 1 }).Should().BeFalse();
        CollectionRules.Unique(new List<string?> { null, "a", null }).Should().BeFalse();
        CollectionRules.Unique(new Collection<int> { 2, 2 }).Should().BeFalse();
        CollectionRules.Unique(ImmutableArray.Create(3, 3)).Should().BeFalse();
        CollectionRules.Unique(Repeat(7, 2)).Should().BeFalse();
    }

    [Theory]
    [InlineData(32)]
    [InlineData(33)]
    [InlineData(100)]
    public void Unique_handles_collections_above_and_below_the_pairwise_limit(int count)
    {
        int[] distinct = new int[count];
        for (int i = 0; i < count; i++)
        {
            distinct[i] = i;
        }

        int[] duplicated = (int[])distinct.Clone();
        duplicated[count - 1] = 0;

        CollectionRules.Unique(distinct).Should().BeTrue();
        CollectionRules.Unique(new List<int>(distinct)).Should().BeTrue();
        CollectionRules.Unique(new Collection<int>(distinct)).Should().BeTrue();
        CollectionRules.Unique(Sequence(count)).Should().BeTrue();
        CollectionRules.Unique(duplicated).Should().BeFalse();
        CollectionRules.Unique(new Collection<int>(duplicated)).Should().BeFalse();
        CollectionRules.Unique(Echo(duplicated)).Should().BeFalse();
    }

    [Fact]
    public void In_accepts_only_listed_values_and_passes_null()
    {
        SetRules.In(2, 1, 2, 3).Should().BeTrue();
        SetRules.In("b", "a", "b").Should().BeTrue();
        SetRules.In<string?>(null, "a", "b").Should().BeTrue();
        SetRules.In<int?>(null, 1).Should().BeTrue();
        SetRules.In(4, 1, 2, 3).Should().BeFalse();
        SetRules.In("B", "a", "b").Should().BeFalse();
        SetRules.In(1, Array.Empty<int>()).Should().BeFalse();
    }

    [Fact]
    public void NotIn_rejects_listed_values_and_passes_null()
    {
        SetRules.NotIn(4, 1, 2, 3).Should().BeTrue();
        SetRules.NotIn("Admin", s_reserved).Should().BeTrue();
        SetRules.NotIn<string?>(null, s_reserved).Should().BeTrue();
        SetRules.NotIn("admin", s_reserved).Should().BeFalse();
        SetRules.NotIn<int?>(1, 1, 2).Should().BeFalse();
    }

    [Fact]
    public void Rules_do_not_allocate_on_valid_input()
    {
        var collection = new Collection<int> { 1, 2, 3 };
        var hashSet = new HashSet<int> { 1, 2, 3 };
        IEnumerable<int> sequence = Sequence(3);
        AllocationAssert.NoAllocations(() => s_sink = CollectionRules.MinCount(s_numbers, 1));
        AllocationAssert.NoAllocations(() => s_sink = CollectionRules.MaxCount(s_names, 3));
        AllocationAssert.NoAllocations(() => s_sink = CollectionRules.Count(hashSet, 1, 3));
        AllocationAssert.NoAllocations(() => s_sink = CollectionRules.Unique(s_numbers));
        AllocationAssert.NoAllocations(() => s_sink = CollectionRules.Unique(s_names));
        AllocationAssert.NoAllocations(() => s_sink = CollectionRules.Unique(collection));
        AllocationAssert.NoAllocations(() => s_sink = CollectionRules.Unique(hashSet));
        AllocationAssert.NoAllocations(() => s_sink = SetRules.In(2, s_allowed));
        AllocationAssert.NoAllocations(() => s_sink = SetRules.NotIn("user", s_reserved));
    }

    [Fact]
    public void Unique_allocates_only_a_hash_set_for_large_collections()
    {
        int[] large = new int[64];
        for (int i = 0; i < large.Length; i++)
        {
            large[i] = i;
        }

        (AllocationAssert.Measure(() => s_sink = CollectionRules.Unique(large)) > 0).Should().BeTrue();
    }

    [Fact]
    public void Stubs_bind_to_collection_chains_and_any_value()
    {
        Type enumerable = typeof(IRuleBuilder<Order, IEnumerable<int>>);
        StubBinding.BoundType(() => StubBinding.Chain<List<int>>().MinCount(1)).Should().Be(enumerable);
        StubBinding.BoundType(() => StubBinding.Chain<int[]>().MaxCount(3)).Should().Be(enumerable);
        StubBinding.BoundType(() => StubBinding.Chain<IReadOnlyList<int>>().Count(1, 3)).Should().Be(enumerable);
        StubBinding.BoundType(() => StubBinding.Chain<HashSet<int>>().Unique()).Should().Be(enumerable);
        StubBinding.BoundType(() => StubBinding.Chain<int>().In(1, 2, 3)).Should().Be(typeof(IRuleBuilder<Order, int>));
        StubBinding.BoundType(() => StubBinding.Chain<string>().NotIn("admin", "root")).Should().Be(typeof(IRuleBuilder<Order, string>));
    }

    private static IEnumerable<int> Sequence(int count)
    {
        for (int i = 0; i < count; i++)
        {
            yield return i;
        }
    }

    private static IEnumerable<int> Repeat(int value, int count)
    {
        for (int i = 0; i < count; i++)
        {
            yield return value;
        }
    }

    private static IEnumerable<int> Echo(int[] values)
    {
        foreach (int value in values)
        {
            yield return value;
        }
    }
}
