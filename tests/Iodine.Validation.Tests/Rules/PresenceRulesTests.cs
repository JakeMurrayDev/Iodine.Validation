using System.Collections.ObjectModel;

namespace Iodine.Validation.Tests.Rules;

public class PresenceRulesTests
{
    private static readonly List<int> s_list = [1, 2, 3];
    private static readonly int[] s_emptyArray = [];
    private static readonly string s_text = "text";
    private static bool s_sink;

    [Fact]
    public void NotNull_fails_only_on_null()
    {
        Assert.True(PresenceRules.NotNull("x"));
        Assert.True(PresenceRules.NotNull(""));
        Assert.True(PresenceRules.NotNull<int?>(0));
        Assert.True(PresenceRules.NotNull(0));
        Assert.False(PresenceRules.NotNull<string>(null));
        Assert.False(PresenceRules.NotNull<int?>(null));
    }

    [Fact]
    public void Null_passes_only_on_null()
    {
        Assert.True(PresenceRules.Null<string>(null));
        Assert.True(PresenceRules.Null<int?>(null));
        Assert.False(PresenceRules.Null("x"));
        Assert.False(PresenceRules.Null<int?>(0));
    }

    [Fact]
    public void NotEmpty_on_strings_fails_on_null_empty_and_white_space()
    {
        Assert.True(PresenceRules.NotEmpty("x"));
        Assert.True(PresenceRules.NotEmpty(" x "));
        Assert.False(PresenceRules.NotEmpty((string?)null));
        Assert.False(PresenceRules.NotEmpty(""));
        Assert.False(PresenceRules.NotEmpty(" \t\n"));
    }

    [Fact]
    public void Empty_on_strings_passes_on_null_empty_and_white_space()
    {
        Assert.True(PresenceRules.Empty((string?)null));
        Assert.True(PresenceRules.Empty(""));
        Assert.True(PresenceRules.Empty("  "));
        Assert.False(PresenceRules.Empty("x"));
    }

    [Fact]
    public void NotEmpty_on_collections_checks_for_an_element()
    {
        Assert.True(PresenceRules.NotEmpty(s_list));
        Assert.True(PresenceRules.NotEmpty(new HashSet<int> { 1 }));
        Assert.True(PresenceRules.NotEmpty(new ReadOnlyCollection<int>([1])));
        Assert.True(PresenceRules.NotEmpty(Sequence(1)));
        Assert.False(PresenceRules.NotEmpty(s_emptyArray));
        Assert.False(PresenceRules.NotEmpty(new List<string>()));
        Assert.False(PresenceRules.NotEmpty(Sequence(0)));
        Assert.False(PresenceRules.NotEmpty((IEnumerable<int>?)null));
    }

    [Fact]
    public void Empty_on_collections_passes_on_null_or_no_elements()
    {
        Assert.True(PresenceRules.Empty((IEnumerable<int>?)null));
        Assert.True(PresenceRules.Empty(s_emptyArray));
        Assert.True(PresenceRules.Empty(Sequence(0)));
        Assert.False(PresenceRules.Empty(s_list));
        Assert.False(PresenceRules.Empty(Sequence(2)));
    }

    [Fact]
    public void NotEmpty_on_value_types_fails_on_default()
    {
        Assert.True(PresenceRules.NotEmpty(1));
        Assert.True(PresenceRules.NotEmpty(Guid.NewGuid()));
        Assert.True(PresenceRules.NotEmpty(new DateOnly(2026, 1, 1)));
        Assert.False(PresenceRules.NotEmpty(0));
        Assert.False(PresenceRules.NotEmpty(Guid.Empty));
        Assert.False(PresenceRules.NotEmpty(default(DateTime)));
    }

    [Fact]
    public void NotEmpty_on_nullable_value_types_fails_on_null_and_default()
    {
        Assert.True(PresenceRules.NotEmpty((int?)5));
        Assert.False(PresenceRules.NotEmpty((int?)0));
        Assert.False(PresenceRules.NotEmpty((int?)null));
    }

    [Fact]
    public void Empty_on_value_types_passes_on_default_and_null()
    {
        Assert.True(PresenceRules.Empty(0));
        Assert.True(PresenceRules.Empty((int?)null));
        Assert.True(PresenceRules.Empty((int?)0));
        Assert.False(PresenceRules.Empty(3));
        Assert.False(PresenceRules.Empty((int?)3));
    }

    [Fact]
    public void Rules_do_not_allocate_on_valid_input()
    {
        string? missing = null;
        int? nullableNumber = 7;
        int? noNumber = null;
        AllocationAssert.NoAllocations(() => s_sink = PresenceRules.NotNull(s_text));
        AllocationAssert.NoAllocations(() => s_sink = PresenceRules.NotNull(nullableNumber));
        AllocationAssert.NoAllocations(() => s_sink = PresenceRules.Null(missing));
        AllocationAssert.NoAllocations(() => s_sink = PresenceRules.Null(noNumber));
        AllocationAssert.NoAllocations(() => s_sink = PresenceRules.NotEmpty(s_text));
        AllocationAssert.NoAllocations(() => s_sink = PresenceRules.NotEmpty(s_list));
        AllocationAssert.NoAllocations(() => s_sink = PresenceRules.NotEmpty(42));
        AllocationAssert.NoAllocations(() => s_sink = PresenceRules.NotEmpty(nullableNumber));
        AllocationAssert.NoAllocations(() => s_sink = PresenceRules.Empty(missing));
        AllocationAssert.NoAllocations(() => s_sink = PresenceRules.Empty(s_emptyArray));
        AllocationAssert.NoAllocations(() => s_sink = PresenceRules.Empty(0));
        AllocationAssert.NoAllocations(() => s_sink = PresenceRules.Empty(noNumber));
    }

    [Fact]
    public void Stubs_bind_to_the_overload_for_the_property_type()
    {
        Assert.Equal(typeof(IRuleBuilder<Order, string>), StubBinding.BoundType(() => StubBinding.Chain<string>().NotEmpty()));
        Assert.Equal(typeof(IRuleBuilder<Order, IEnumerable<int>>), StubBinding.BoundType(() => StubBinding.Chain<List<int>>().NotEmpty()));
        Assert.Equal(typeof(IRuleBuilder<Order, IEnumerable<int>>), StubBinding.BoundType(() => StubBinding.Chain<int[]>().Empty()));
        Assert.Equal(typeof(IRuleBuilder<Order, int>), StubBinding.BoundType(() => StubBinding.Chain<int>().NotEmpty()));
        Assert.Equal(typeof(IRuleBuilder<Order, int?>), StubBinding.BoundType(() => StubBinding.Chain<int?>().NotEmpty()));
        Assert.Equal(typeof(IRuleBuilder<Order, string>), StubBinding.BoundType(() => StubBinding.Chain<string>().Empty()));
        Assert.Equal(typeof(IRuleBuilder<Order, Guid>), StubBinding.BoundType(() => StubBinding.Chain<Guid>().Empty()));
        Assert.Equal(typeof(IRuleBuilder<Order, DateTime?>), StubBinding.BoundType(() => StubBinding.Chain<DateTime?>().Empty()));
        Assert.Equal(typeof(IRuleBuilder<Order, Order>), StubBinding.BoundType(() => StubBinding.Chain<Order>().NotNull()));
        Assert.Equal(typeof(IRuleBuilder<Order, string>), StubBinding.BoundType(() => StubBinding.Chain<string>().Null()));
    }

    private static IEnumerable<int> Sequence(int count)
    {
        for (int i = 0; i < count; i++)
        {
            yield return i;
        }
    }
}
