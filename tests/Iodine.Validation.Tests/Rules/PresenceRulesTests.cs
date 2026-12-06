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
        PresenceRules.NotNull("x").Should().BeTrue();
        PresenceRules.NotNull("").Should().BeTrue();
        PresenceRules.NotNull<int?>(0).Should().BeTrue();
        PresenceRules.NotNull(0).Should().BeTrue();
        PresenceRules.NotNull<string>(null).Should().BeFalse();
        PresenceRules.NotNull<int?>(null).Should().BeFalse();
    }

    [Fact]
    public void Null_passes_only_on_null()
    {
        PresenceRules.Null<string>(null).Should().BeTrue();
        PresenceRules.Null<int?>(null).Should().BeTrue();
        PresenceRules.Null("x").Should().BeFalse();
        PresenceRules.Null<int?>(0).Should().BeFalse();
    }

    [Fact]
    public void NotEmpty_on_strings_fails_on_null_empty_and_white_space()
    {
        PresenceRules.NotEmpty("x").Should().BeTrue();
        PresenceRules.NotEmpty(" x ").Should().BeTrue();
        PresenceRules.NotEmpty((string?)null).Should().BeFalse();
        PresenceRules.NotEmpty("").Should().BeFalse();
        PresenceRules.NotEmpty(" \t\n").Should().BeFalse();
    }

    [Fact]
    public void Empty_on_strings_passes_on_null_empty_and_white_space()
    {
        PresenceRules.Empty((string?)null).Should().BeTrue();
        PresenceRules.Empty("").Should().BeTrue();
        PresenceRules.Empty("  ").Should().BeTrue();
        PresenceRules.Empty("x").Should().BeFalse();
    }

    [Fact]
    public void NotEmpty_on_collections_checks_for_an_element()
    {
        PresenceRules.NotEmpty(s_list).Should().BeTrue();
        PresenceRules.NotEmpty(new HashSet<int> { 1 }).Should().BeTrue();
        PresenceRules.NotEmpty(new ReadOnlyCollection<int>([1])).Should().BeTrue();
        PresenceRules.NotEmpty(Sequence(1)).Should().BeTrue();
        PresenceRules.NotEmpty(s_emptyArray).Should().BeFalse();
        PresenceRules.NotEmpty(new List<string>()).Should().BeFalse();
        PresenceRules.NotEmpty(Sequence(0)).Should().BeFalse();
        PresenceRules.NotEmpty((IEnumerable<int>?)null).Should().BeFalse();
    }

    [Fact]
    public void Empty_on_collections_passes_on_null_or_no_elements()
    {
        PresenceRules.Empty((IEnumerable<int>?)null).Should().BeTrue();
        PresenceRules.Empty(s_emptyArray).Should().BeTrue();
        PresenceRules.Empty(Sequence(0)).Should().BeTrue();
        PresenceRules.Empty(s_list).Should().BeFalse();
        PresenceRules.Empty(Sequence(2)).Should().BeFalse();
    }

    [Fact]
    public void NotEmpty_on_value_types_fails_on_default()
    {
        PresenceRules.NotEmpty(1).Should().BeTrue();
        PresenceRules.NotEmpty(Guid.NewGuid()).Should().BeTrue();
        PresenceRules.NotEmpty(new DateOnly(2026, 1, 1)).Should().BeTrue();
        PresenceRules.NotEmpty(0).Should().BeFalse();
        PresenceRules.NotEmpty(Guid.Empty).Should().BeFalse();
        PresenceRules.NotEmpty(default(DateTime)).Should().BeFalse();
    }

    [Fact]
    public void NotEmpty_on_nullable_value_types_fails_on_null_and_default()
    {
        PresenceRules.NotEmpty((int?)5).Should().BeTrue();
        PresenceRules.NotEmpty((int?)0).Should().BeFalse();
        PresenceRules.NotEmpty((int?)null).Should().BeFalse();
    }

    [Fact]
    public void Empty_on_value_types_passes_on_default_and_null()
    {
        PresenceRules.Empty(0).Should().BeTrue();
        PresenceRules.Empty((int?)null).Should().BeTrue();
        PresenceRules.Empty((int?)0).Should().BeTrue();
        PresenceRules.Empty(3).Should().BeFalse();
        PresenceRules.Empty((int?)3).Should().BeFalse();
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
        StubBinding.BoundType(() => StubBinding.Chain<string>().NotEmpty()).Should().Be(typeof(IRuleBuilder<Order, string>));
        StubBinding.BoundType(() => StubBinding.Chain<List<int>>().NotEmpty()).Should().Be(typeof(IRuleBuilder<Order, IEnumerable<int>>));
        StubBinding.BoundType(() => StubBinding.Chain<int[]>().Empty()).Should().Be(typeof(IRuleBuilder<Order, IEnumerable<int>>));
        StubBinding.BoundType(() => StubBinding.Chain<int>().NotEmpty()).Should().Be(typeof(IRuleBuilder<Order, int>));
        StubBinding.BoundType(() => StubBinding.Chain<int?>().NotEmpty()).Should().Be(typeof(IRuleBuilder<Order, int?>));
        StubBinding.BoundType(() => StubBinding.Chain<string>().Empty()).Should().Be(typeof(IRuleBuilder<Order, string>));
        StubBinding.BoundType(() => StubBinding.Chain<Guid>().Empty()).Should().Be(typeof(IRuleBuilder<Order, Guid>));
        StubBinding.BoundType(() => StubBinding.Chain<DateTime?>().Empty()).Should().Be(typeof(IRuleBuilder<Order, DateTime?>));
        StubBinding.BoundType(() => StubBinding.Chain<Order>().NotNull()).Should().Be(typeof(IRuleBuilder<Order, Order>));
        StubBinding.BoundType(() => StubBinding.Chain<string>().Null()).Should().Be(typeof(IRuleBuilder<Order, string>));
    }

    private static IEnumerable<int> Sequence(int count)
    {
        for (int i = 0; i < count; i++)
        {
            yield return i;
        }
    }
}
