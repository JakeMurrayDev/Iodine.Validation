namespace Iodine.Validation.Tests.Rules;

public class ComparisonRulesTests
{
    private static readonly DateOnly s_today = new(2026, 12, 6);
    private static bool s_sink;

    [Fact]
    public void Equal_uses_default_equality_and_ordinal_strings()
    {
        ComparisonRules.Equal(5, 5).Should().BeTrue();
        ComparisonRules.Equal("abc", "abc").Should().BeTrue();
        ComparisonRules.Equal<string?>(null, null).Should().BeTrue();
        ComparisonRules.Equal<int?>(null, null).Should().BeTrue();
        ComparisonRules.Equal("abc", "ABC").Should().BeFalse();
        ComparisonRules.Equal(5, 6).Should().BeFalse();
        ComparisonRules.Equal<string?>(null, "abc").Should().BeFalse();
        ComparisonRules.Equal<int?>(5, null).Should().BeFalse();
    }

    [Fact]
    public void NotEqual_is_the_negation_of_Equal()
    {
        ComparisonRules.NotEqual(5, 6).Should().BeTrue();
        ComparisonRules.NotEqual("abc", "ABC").Should().BeTrue();
        ComparisonRules.NotEqual<string?>(null, "abc").Should().BeTrue();
        ComparisonRules.NotEqual(5, 5).Should().BeFalse();
        ComparisonRules.NotEqual<string?>(null, null).Should().BeFalse();
    }

    [Fact]
    public void LessThan_compares_with_generic_math()
    {
        ComparisonRules.LessThan(1, 2).Should().BeTrue();
        ComparisonRules.LessThan(1.5m, 2m).Should().BeTrue();
        ComparisonRules.LessThan(s_today, s_today.AddDays(1)).Should().BeTrue();
        ComparisonRules.LessThan(2, 2).Should().BeFalse();
        ComparisonRules.LessThan(3, 2).Should().BeFalse();
    }

    [Fact]
    public void Ordering_rules_compare_strings_ordinally_and_pass_null()
    {
        ComparisonRules.LessThan("B", "a").Should().BeTrue();
        ComparisonRules.GreaterThan("B", "a").Should().BeFalse();
        ComparisonRules.InclusiveBetween("b", "a", "c").Should().BeTrue();
        ComparisonRules.LessThan<string?>(null, "a").Should().BeTrue();
        ComparisonRules.GreaterThanOrEqual<string?>("a", null).Should().BeTrue();
        ComparisonRules.ExclusiveBetween<string?>("a", null, "c").Should().BeTrue();
    }

    [Fact]
    public void LessThanOrEqual_includes_equal_values()
    {
        ComparisonRules.LessThanOrEqual(2, 2).Should().BeTrue();
        ComparisonRules.LessThanOrEqual(1, 2).Should().BeTrue();
        ComparisonRules.LessThanOrEqual(3, 2).Should().BeFalse();
    }

    [Fact]
    public void GreaterThan_compares_with_generic_math()
    {
        ComparisonRules.GreaterThan(3, 2).Should().BeTrue();
        ComparisonRules.GreaterThan(TimeSpan.FromHours(2), TimeSpan.FromHours(1)).Should().BeTrue();
        ComparisonRules.GreaterThan(2, 2).Should().BeFalse();
        ComparisonRules.GreaterThan(double.NaN, 0d).Should().BeFalse();
    }

    [Fact]
    public void GreaterThanOrEqual_includes_equal_values()
    {
        ComparisonRules.GreaterThanOrEqual(2, 2).Should().BeTrue();
        ComparisonRules.GreaterThanOrEqual(3L, 2L).Should().BeTrue();
        ComparisonRules.GreaterThanOrEqual(1, 2).Should().BeFalse();
    }

    [Fact]
    public void Ordering_rules_pass_on_null_values()
    {
        int? none = null;
        ComparisonRules.LessThan(none, 0).Should().BeTrue();
        ComparisonRules.LessThanOrEqual(none, 0).Should().BeTrue();
        ComparisonRules.GreaterThan(none, 0).Should().BeTrue();
        ComparisonRules.GreaterThanOrEqual(none, 0).Should().BeTrue();
        ComparisonRules.InclusiveBetween(none, 1, 2).Should().BeTrue();
        ComparisonRules.ExclusiveBetween(none, 1, 2).Should().BeTrue();
        ComparisonRules.GreaterThan((int?)5, none).Should().BeTrue();
        ComparisonRules.LessThan(none, none).Should().BeTrue();
        ComparisonRules.LessThanOrEqual((int?)5, none).Should().BeTrue();
        ComparisonRules.GreaterThanOrEqual(none, (int?)5).Should().BeTrue();
    }

    [Fact]
    public void Ordering_rules_compare_nullable_values_that_are_present()
    {
        ComparisonRules.LessThan((int?)1, 2).Should().BeTrue();
        ComparisonRules.LessThan((int?)2, 2).Should().BeFalse();
        ComparisonRules.LessThanOrEqual((int?)2, 2).Should().BeTrue();
        ComparisonRules.LessThanOrEqual((int?)3, (int?)2).Should().BeFalse();
        ComparisonRules.GreaterThan((int?)3, (int?)2).Should().BeTrue();
        ComparisonRules.GreaterThan((int?)2, 2).Should().BeFalse();
        ComparisonRules.GreaterThanOrEqual((int?)2, 2).Should().BeTrue();
        ComparisonRules.GreaterThanOrEqual((int?)1, (int?)2).Should().BeFalse();
        ComparisonRules.LessThan((int?)3, (int?)2).Should().BeFalse();
    }

    [Fact]
    public void InclusiveBetween_includes_both_bounds()
    {
        ComparisonRules.InclusiveBetween(1, 1, 3).Should().BeTrue();
        ComparisonRules.InclusiveBetween(3, 1, 3).Should().BeTrue();
        ComparisonRules.InclusiveBetween((int?)2, 1, 3).Should().BeTrue();
        ComparisonRules.InclusiveBetween(0, 1, 3).Should().BeFalse();
        ComparisonRules.InclusiveBetween(4, 1, 3).Should().BeFalse();
        ComparisonRules.InclusiveBetween((int?)4, 1, 3).Should().BeFalse();
    }

    [Fact]
    public void ExclusiveBetween_excludes_both_bounds()
    {
        ComparisonRules.ExclusiveBetween(2, 1, 3).Should().BeTrue();
        ComparisonRules.ExclusiveBetween((int?)2, 1, 3).Should().BeTrue();
        ComparisonRules.ExclusiveBetween(1, 1, 3).Should().BeFalse();
        ComparisonRules.ExclusiveBetween(3, 1, 3).Should().BeFalse();
        ComparisonRules.ExclusiveBetween((int?)3, 1, 3).Should().BeFalse();
    }

    [Fact]
    public void Rules_do_not_allocate_on_valid_input()
    {
        int? present = 5;
        int? absent = null;
        DateOnly later = s_today.AddDays(1);
        AllocationAssert.NoAllocations(() => s_sink = ComparisonRules.Equal(5, 5));
        AllocationAssert.NoAllocations(() => s_sink = ComparisonRules.Equal("abc", "abc"));
        AllocationAssert.NoAllocations(() => s_sink = ComparisonRules.Equal(present, present));
        AllocationAssert.NoAllocations(() => s_sink = ComparisonRules.NotEqual(s_today, later));
        AllocationAssert.NoAllocations(() => s_sink = ComparisonRules.LessThan(s_today, later));
        AllocationAssert.NoAllocations(() => s_sink = ComparisonRules.LessThan(present, 6));
        AllocationAssert.NoAllocations(() => s_sink = ComparisonRules.LessThan(present, absent));
        AllocationAssert.NoAllocations(() => s_sink = ComparisonRules.LessThanOrEqual(1.5m, 2m));
        AllocationAssert.NoAllocations(() => s_sink = ComparisonRules.LessThanOrEqual(present, 5));
        AllocationAssert.NoAllocations(() => s_sink = ComparisonRules.LessThanOrEqual(present, present));
        AllocationAssert.NoAllocations(() => s_sink = ComparisonRules.GreaterThan(later, s_today));
        AllocationAssert.NoAllocations(() => s_sink = ComparisonRules.GreaterThan(present, 4));
        AllocationAssert.NoAllocations(() => s_sink = ComparisonRules.GreaterThan(absent, present));
        AllocationAssert.NoAllocations(() => s_sink = ComparisonRules.GreaterThanOrEqual(5, 5));
        AllocationAssert.NoAllocations(() => s_sink = ComparisonRules.GreaterThanOrEqual(present, 5));
        AllocationAssert.NoAllocations(() => s_sink = ComparisonRules.GreaterThanOrEqual(present, present));
        AllocationAssert.NoAllocations(() => s_sink = ComparisonRules.InclusiveBetween(5, 1, 10));
        AllocationAssert.NoAllocations(() => s_sink = ComparisonRules.InclusiveBetween("b", "a", "c"));
        AllocationAssert.NoAllocations(() => s_sink = ComparisonRules.InclusiveBetween(present, 1, 10));
        AllocationAssert.NoAllocations(() => s_sink = ComparisonRules.ExclusiveBetween(5.0, 1.0, 10.0));
        AllocationAssert.NoAllocations(() => s_sink = ComparisonRules.ExclusiveBetween(present, 1, 10));
    }

    [Fact]
    public void Stubs_bind_constants_and_selectors()
    {
        StubBinding.BoundType(() => StubBinding.Chain<string>().Equal("x")).Should().Be(typeof(IRuleBuilder<Order, string>));
        StubBinding.BoundType(() => StubBinding.Chain<string>().Equal(x => x.Password!)).Should().Be(typeof(IRuleBuilder<Order, string>));
        StubBinding.BoundType(() => StubBinding.Chain<string>().NotEqual(x => x.Password!)).Should().Be(typeof(IRuleBuilder<Order, string>));
        StubBinding.BoundType(() => StubBinding.Chain<int>().NotEqual(0)).Should().Be(typeof(IRuleBuilder<Order, int>));
        StubBinding.BoundType(() => StubBinding.Chain<decimal>().GreaterThan(0)).Should().Be(typeof(IRuleBuilder<Order, decimal>));
        StubBinding.BoundType(() => StubBinding.Chain<DateOnly>().GreaterThan(x => x.Start)).Should().Be(typeof(IRuleBuilder<Order, DateOnly>));
        StubBinding.BoundType(() => StubBinding.Chain<DateOnly>().GreaterThanOrEqual(x => x.Start)).Should().Be(typeof(IRuleBuilder<Order, DateOnly>));
        StubBinding.BoundType(() => StubBinding.Chain<int>().LessThan(100)).Should().Be(typeof(IRuleBuilder<Order, int>));
        StubBinding.BoundType(() => StubBinding.Chain<int>().LessThanOrEqual(x => x.MaxQuantity)).Should().Be(typeof(IRuleBuilder<Order, int>));
        StubBinding.BoundType(() => StubBinding.Chain<int?>().GreaterThan(0)).Should().Be(typeof(IRuleBuilder<Order, int?>));
        StubBinding.BoundType(() => StubBinding.Chain<int?>().LessThan(x => x.MaxQuantity)).Should().Be(typeof(IRuleBuilder<Order, int?>));
        StubBinding.BoundType(() => StubBinding.Chain<int?>().LessThanOrEqual(x => x.MinQuantity)).Should().Be(typeof(IRuleBuilder<Order, int?>));
        StubBinding.BoundType(() => StubBinding.Chain<int?>().GreaterThanOrEqual(x => x.MinQuantity)).Should().Be(typeof(IRuleBuilder<Order, int?>));
        StubBinding.BoundType(() => StubBinding.Chain<int>().InclusiveBetween(1, 10)).Should().Be(typeof(IRuleBuilder<Order, int>));
        StubBinding.BoundType(() => StubBinding.Chain<DateOnly>().InclusiveBetween(x => x.Start, x => x.End)).Should().Be(typeof(IRuleBuilder<Order, DateOnly>));
        StubBinding.BoundType(() => StubBinding.Chain<int?>().ExclusiveBetween(0, 10)).Should().Be(typeof(IRuleBuilder<Order, int?>));
        StubBinding.BoundType(() => StubBinding.Chain<int?>().ExclusiveBetween(x => x.MaxQuantity, x => x.MaxQuantity)).Should().Be(typeof(IRuleBuilder<Order, int?>));
    }
}
