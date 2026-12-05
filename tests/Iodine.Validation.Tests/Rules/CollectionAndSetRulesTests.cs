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
        Assert.True(CollectionRules.MinCount(s_numbers, 5));
        Assert.True(CollectionRules.MinCount(Sequence(10), 3));
        Assert.True(CollectionRules.MinCount((IEnumerable<int>?)null, 3));
        Assert.False(CollectionRules.MinCount(s_numbers, 6));
        Assert.False(CollectionRules.MinCount(Sequence(2), 3));
    }

    [Fact]
    public void MaxCount_includes_the_bound_and_passes_null()
    {
        Assert.True(CollectionRules.MaxCount(s_numbers, 5));
        Assert.True(CollectionRules.MaxCount(Sequence(3), 3));
        Assert.True(CollectionRules.MaxCount((IEnumerable<int>?)null, 0));
        Assert.True(CollectionRules.MaxCount(s_numbers, int.MaxValue));
        Assert.False(CollectionRules.MaxCount(s_numbers, 4));
        Assert.False(CollectionRules.MaxCount(Sequence(4), 3));
    }

    [Fact]
    public void Count_includes_both_bounds_and_passes_null()
    {
        Assert.True(CollectionRules.Count(s_names, 1, 3));
        Assert.True(CollectionRules.Count(Sequence(2), 2, 2));
        Assert.True(CollectionRules.Count((IEnumerable<int>?)null, 1, 3));
        Assert.False(CollectionRules.Count(s_names, 4, 10));
        Assert.False(CollectionRules.Count(Sequence(4), 1, 3));
    }

    [Fact]
    public void Unique_detects_duplicates_in_every_collection_shape()
    {
        Assert.True(CollectionRules.Unique(s_numbers));
        Assert.True(CollectionRules.Unique(s_names));
        Assert.True(CollectionRules.Unique(new Collection<int> { 1, 2 }));
        Assert.True(CollectionRules.Unique(ImmutableArray.Create(1, 2)));
        Assert.True(CollectionRules.Unique(Sequence(5)));
        Assert.True(CollectionRules.Unique(Array.Empty<int>()));
        Assert.True(CollectionRules.Unique((IEnumerable<int>?)null));
        Assert.False(CollectionRules.Unique(new[] { 1, 2, 1 }));
        Assert.False(CollectionRules.Unique(new List<string?> { null, "a", null }));
        Assert.False(CollectionRules.Unique(new Collection<int> { 2, 2 }));
        Assert.False(CollectionRules.Unique(ImmutableArray.Create(3, 3)));
        Assert.False(CollectionRules.Unique(Repeat(7, 2)));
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

        Assert.True(CollectionRules.Unique(distinct));
        Assert.True(CollectionRules.Unique(new List<int>(distinct)));
        Assert.True(CollectionRules.Unique(new Collection<int>(distinct)));
        Assert.True(CollectionRules.Unique(Sequence(count)));
        Assert.False(CollectionRules.Unique(duplicated));
        Assert.False(CollectionRules.Unique(new Collection<int>(duplicated)));
        Assert.False(CollectionRules.Unique(Echo(duplicated)));
    }

    [Fact]
    public void In_accepts_only_listed_values_and_passes_null()
    {
        Assert.True(SetRules.In(2, 1, 2, 3));
        Assert.True(SetRules.In("b", "a", "b"));
        Assert.True(SetRules.In<string?>(null, "a", "b"));
        Assert.True(SetRules.In<int?>(null, 1));
        Assert.False(SetRules.In(4, 1, 2, 3));
        Assert.False(SetRules.In("B", "a", "b"));
        Assert.False(SetRules.In(1, Array.Empty<int>()));
    }

    [Fact]
    public void NotIn_rejects_listed_values_and_passes_null()
    {
        Assert.True(SetRules.NotIn(4, 1, 2, 3));
        Assert.True(SetRules.NotIn("Admin", s_reserved));
        Assert.True(SetRules.NotIn<string?>(null, s_reserved));
        Assert.False(SetRules.NotIn("admin", s_reserved));
        Assert.False(SetRules.NotIn<int?>(1, 1, 2));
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

        Assert.True(AllocationAssert.Measure(() => s_sink = CollectionRules.Unique(large)) > 0);
    }

    [Fact]
    public void Stubs_bind_to_collection_chains_and_any_value()
    {
        Type enumerable = typeof(IRuleBuilder<Order, IEnumerable<int>>);
        Assert.Equal(enumerable, StubBinding.BoundType(() => StubBinding.Chain<List<int>>().MinCount(1)));
        Assert.Equal(enumerable, StubBinding.BoundType(() => StubBinding.Chain<int[]>().MaxCount(3)));
        Assert.Equal(enumerable, StubBinding.BoundType(() => StubBinding.Chain<IReadOnlyList<int>>().Count(1, 3)));
        Assert.Equal(enumerable, StubBinding.BoundType(() => StubBinding.Chain<HashSet<int>>().Unique()));
        Assert.Equal(typeof(IRuleBuilder<Order, int>), StubBinding.BoundType(() => StubBinding.Chain<int>().In(1, 2, 3)));
        Assert.Equal(typeof(IRuleBuilder<Order, string>), StubBinding.BoundType(() => StubBinding.Chain<string>().NotIn("admin", "root")));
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
