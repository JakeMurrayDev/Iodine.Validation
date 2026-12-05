namespace Iodine.Validation.Tests.Rules;

public class ComparisonRulesTests
{
    private static readonly DateOnly s_today = new(2026, 12, 6);
    private static bool s_sink;

    [Fact]
    public void Equal_uses_default_equality_and_ordinal_strings()
    {
        Assert.True(ComparisonRules.Equal(5, 5));
        Assert.True(ComparisonRules.Equal("abc", "abc"));
        Assert.True(ComparisonRules.Equal<string?>(null, null));
        Assert.True(ComparisonRules.Equal<int?>(null, null));
        Assert.False(ComparisonRules.Equal("abc", "ABC"));
        Assert.False(ComparisonRules.Equal(5, 6));
        Assert.False(ComparisonRules.Equal<string?>(null, "abc"));
        Assert.False(ComparisonRules.Equal<int?>(5, null));
    }

    [Fact]
    public void NotEqual_is_the_negation_of_Equal()
    {
        Assert.True(ComparisonRules.NotEqual(5, 6));
        Assert.True(ComparisonRules.NotEqual("abc", "ABC"));
        Assert.True(ComparisonRules.NotEqual<string?>(null, "abc"));
        Assert.False(ComparisonRules.NotEqual(5, 5));
        Assert.False(ComparisonRules.NotEqual<string?>(null, null));
    }

    [Fact]
    public void LessThan_compares_with_generic_math()
    {
        Assert.True(ComparisonRules.LessThan(1, 2));
        Assert.True(ComparisonRules.LessThan(1.5m, 2m));
        Assert.True(ComparisonRules.LessThan(s_today, s_today.AddDays(1)));
        Assert.False(ComparisonRules.LessThan(2, 2));
        Assert.False(ComparisonRules.LessThan(3, 2));
    }

    [Fact]
    public void Ordering_rules_compare_strings_ordinally_and_pass_null()
    {
        Assert.True(ComparisonRules.LessThan("B", "a"));
        Assert.False(ComparisonRules.GreaterThan("B", "a"));
        Assert.True(ComparisonRules.InclusiveBetween("b", "a", "c"));
        Assert.True(ComparisonRules.LessThan<string?>(null, "a"));
        Assert.True(ComparisonRules.GreaterThanOrEqual<string?>("a", null));
        Assert.True(ComparisonRules.ExclusiveBetween<string?>("a", null, "c"));
    }

    [Fact]
    public void LessThanOrEqual_includes_equal_values()
    {
        Assert.True(ComparisonRules.LessThanOrEqual(2, 2));
        Assert.True(ComparisonRules.LessThanOrEqual(1, 2));
        Assert.False(ComparisonRules.LessThanOrEqual(3, 2));
    }

    [Fact]
    public void GreaterThan_compares_with_generic_math()
    {
        Assert.True(ComparisonRules.GreaterThan(3, 2));
        Assert.True(ComparisonRules.GreaterThan(TimeSpan.FromHours(2), TimeSpan.FromHours(1)));
        Assert.False(ComparisonRules.GreaterThan(2, 2));
        Assert.False(ComparisonRules.GreaterThan(double.NaN, 0d));
    }

    [Fact]
    public void GreaterThanOrEqual_includes_equal_values()
    {
        Assert.True(ComparisonRules.GreaterThanOrEqual(2, 2));
        Assert.True(ComparisonRules.GreaterThanOrEqual(3L, 2L));
        Assert.False(ComparisonRules.GreaterThanOrEqual(1, 2));
    }

    [Fact]
    public void Ordering_rules_pass_on_null_values()
    {
        int? none = null;
        Assert.True(ComparisonRules.LessThan(none, 0));
        Assert.True(ComparisonRules.LessThanOrEqual(none, 0));
        Assert.True(ComparisonRules.GreaterThan(none, 0));
        Assert.True(ComparisonRules.GreaterThanOrEqual(none, 0));
        Assert.True(ComparisonRules.InclusiveBetween(none, 1, 2));
        Assert.True(ComparisonRules.ExclusiveBetween(none, 1, 2));
        Assert.True(ComparisonRules.GreaterThan((int?)5, none));
        Assert.True(ComparisonRules.LessThan(none, none));
        Assert.True(ComparisonRules.LessThanOrEqual((int?)5, none));
        Assert.True(ComparisonRules.GreaterThanOrEqual(none, (int?)5));
    }

    [Fact]
    public void Ordering_rules_compare_nullable_values_that_are_present()
    {
        Assert.True(ComparisonRules.LessThan((int?)1, 2));
        Assert.False(ComparisonRules.LessThan((int?)2, 2));
        Assert.True(ComparisonRules.LessThanOrEqual((int?)2, 2));
        Assert.False(ComparisonRules.LessThanOrEqual((int?)3, (int?)2));
        Assert.True(ComparisonRules.GreaterThan((int?)3, (int?)2));
        Assert.False(ComparisonRules.GreaterThan((int?)2, 2));
        Assert.True(ComparisonRules.GreaterThanOrEqual((int?)2, 2));
        Assert.False(ComparisonRules.GreaterThanOrEqual((int?)1, (int?)2));
        Assert.False(ComparisonRules.LessThan((int?)3, (int?)2));
    }

    [Fact]
    public void InclusiveBetween_includes_both_bounds()
    {
        Assert.True(ComparisonRules.InclusiveBetween(1, 1, 3));
        Assert.True(ComparisonRules.InclusiveBetween(3, 1, 3));
        Assert.True(ComparisonRules.InclusiveBetween((int?)2, 1, 3));
        Assert.False(ComparisonRules.InclusiveBetween(0, 1, 3));
        Assert.False(ComparisonRules.InclusiveBetween(4, 1, 3));
        Assert.False(ComparisonRules.InclusiveBetween((int?)4, 1, 3));
    }

    [Fact]
    public void ExclusiveBetween_excludes_both_bounds()
    {
        Assert.True(ComparisonRules.ExclusiveBetween(2, 1, 3));
        Assert.True(ComparisonRules.ExclusiveBetween((int?)2, 1, 3));
        Assert.False(ComparisonRules.ExclusiveBetween(1, 1, 3));
        Assert.False(ComparisonRules.ExclusiveBetween(3, 1, 3));
        Assert.False(ComparisonRules.ExclusiveBetween((int?)3, 1, 3));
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
        Assert.Equal(typeof(IRuleBuilder<Order, string>), StubBinding.BoundType(() => StubBinding.Chain<string>().Equal("x")));
        Assert.Equal(typeof(IRuleBuilder<Order, string>), StubBinding.BoundType(() => StubBinding.Chain<string>().Equal(x => x.Password!)));
        Assert.Equal(typeof(IRuleBuilder<Order, string>), StubBinding.BoundType(() => StubBinding.Chain<string>().NotEqual(x => x.Password!)));
        Assert.Equal(typeof(IRuleBuilder<Order, int>), StubBinding.BoundType(() => StubBinding.Chain<int>().NotEqual(0)));
        Assert.Equal(typeof(IRuleBuilder<Order, decimal>), StubBinding.BoundType(() => StubBinding.Chain<decimal>().GreaterThan(0)));
        Assert.Equal(typeof(IRuleBuilder<Order, DateOnly>), StubBinding.BoundType(() => StubBinding.Chain<DateOnly>().GreaterThan(x => x.Start)));
        Assert.Equal(typeof(IRuleBuilder<Order, DateOnly>), StubBinding.BoundType(() => StubBinding.Chain<DateOnly>().GreaterThanOrEqual(x => x.Start)));
        Assert.Equal(typeof(IRuleBuilder<Order, int>), StubBinding.BoundType(() => StubBinding.Chain<int>().LessThan(100)));
        Assert.Equal(typeof(IRuleBuilder<Order, int>), StubBinding.BoundType(() => StubBinding.Chain<int>().LessThanOrEqual(x => x.MaxQuantity)));
        Assert.Equal(typeof(IRuleBuilder<Order, int?>), StubBinding.BoundType(() => StubBinding.Chain<int?>().GreaterThan(0)));
        Assert.Equal(typeof(IRuleBuilder<Order, int?>), StubBinding.BoundType(() => StubBinding.Chain<int?>().LessThan(x => x.MaxQuantity)));
        Assert.Equal(typeof(IRuleBuilder<Order, int?>), StubBinding.BoundType(() => StubBinding.Chain<int?>().LessThanOrEqual(x => x.MinQuantity)));
        Assert.Equal(typeof(IRuleBuilder<Order, int?>), StubBinding.BoundType(() => StubBinding.Chain<int?>().GreaterThanOrEqual(x => x.MinQuantity)));
        Assert.Equal(typeof(IRuleBuilder<Order, int>), StubBinding.BoundType(() => StubBinding.Chain<int>().InclusiveBetween(1, 10)));
        Assert.Equal(typeof(IRuleBuilder<Order, DateOnly>), StubBinding.BoundType(() => StubBinding.Chain<DateOnly>().InclusiveBetween(x => x.Start, x => x.End)));
        Assert.Equal(typeof(IRuleBuilder<Order, int?>), StubBinding.BoundType(() => StubBinding.Chain<int?>().ExclusiveBetween(0, 10)));
        Assert.Equal(typeof(IRuleBuilder<Order, int?>), StubBinding.BoundType(() => StubBinding.Chain<int?>().ExclusiveBetween(x => x.MaxQuantity, x => x.MaxQuantity)));
    }
}
