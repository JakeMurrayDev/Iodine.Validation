namespace Iodine.Validation.Tests.Results;

public class ResultAllocationTests
{
    private const long InvalidSize = 24;

    private const long ValidationErrorSize = 24;

    private static ValidationResult s_result;

    private static long ArraySize(int length, long elementSize) => Align(24 + (length * elementSize));

    private static long StringSize(int length) => Align(22 + (2L * length));

    private static long Align(long size) => (size + 7) & ~7L;

    [Fact]
    public void Empty_collector_to_result_and_reads_allocate_nothing()
    {
        bool valid = false;
        int count = -1;
        object? value = null;

        AllocationAssert.NoAllocations(() =>
        {
            var collector = new ErrorCollector();
            int start = collector.Count;
            collector.PrefixPaths(start, "Address");
            collector.PrefixPaths(start, "Lines", 3);
            ValidationResult result = collector.ToResult();
            valid = result.IsValid;
            count = result.Errors.Length;
            value = result.Value;
            valid &= result.TryGetValue(out Valid _);
            valid &= result is Valid;
        });

        valid.Should().BeTrue();
        count.Should().Be(0);
        value.Should().NotBeNull();
    }

    [Fact]
    public void One_error_reuses_cached_Invalid_with_zero_allocations()
    {
        RuleDescriptor rule = TestRules.Create("NotEmpty");

        long allocated = AllocationAssert.Measure(() =>
        {
            var collector = new ErrorCollector();
            collector.Add("Name", rule);
            s_result = collector.ToResult();
        });

        allocated.Should().Be(0);
        s_result.IsValid.Should().BeFalse();
        s_result.Errors[0].Path.Should().Be("Name");
    }

    [Fact]
    public void One_error_with_attempted_value_allocates_only_Invalid_and_single_element_array()
    {
        RuleDescriptor rule = TestRules.Create("NotEmpty");
        string attempted = "bad";

        long allocated = AllocationAssert.Measure(() =>
        {
            var collector = new ErrorCollector();
            collector.Add("Name", rule, attempted);
            s_result = collector.ToResult();
        });

        allocated.Should().Be(InvalidSize + ArraySize(1, ValidationErrorSize));
        s_result.IsValid.Should().BeFalse();
        s_result.Errors[0].AttemptedValue.Should().BeSameAs(attempted);
    }

    [Fact]
    public void One_nested_error_reuses_cached_prefixed_path_and_Invalid()
    {
        RuleDescriptor rule = TestRules.Create("NotEmpty");

        long allocated = AllocationAssert.Measure(() =>
        {
            var collector = new ErrorCollector();
            int start = collector.Count;
            collector.Add("City", rule);
            collector.PrefixPaths(start, "Address");
            s_result = collector.ToResult();
        });

        allocated.Should().Be(0);
        s_result.Errors[0].Path.Should().Be("Address.City");
    }

    [Fact]
    public void One_indexed_error_within_cache_bounds_allocates_no_path_string()
    {
        RuleDescriptor rule = TestRules.Create("NotEmpty");
        string attempted = "x";

        long allocated = AllocationAssert.Measure(() =>
        {
            var collector = new ErrorCollector();
            int start = collector.Count;
            collector.Add("Sku", rule, attempted);
            collector.PrefixPaths(start, "Lines", 12);
            s_result = collector.ToResult();
        });

        allocated.Should().Be(InvalidSize + ArraySize(1, ValidationErrorSize));
        s_result.Errors[0].Path.Should().Be("Lines[12].Sku");
    }

    [Fact]
    public void One_indexed_error_past_cache_bounds_allocates_only_Invalid_single_array_and_path_string()
    {
        RuleDescriptor rule = TestRules.Create("NotEmpty");
        string attempted = "x";

        long allocated = AllocationAssert.Measure(() =>
        {
            var collector = new ErrorCollector();
            int start = collector.Count;
            collector.Add("Sku", rule, attempted);
            collector.PrefixPaths(start, "Lines", 100);
            s_result = collector.ToResult();
        });

        allocated.Should().Be(InvalidSize + ArraySize(1, ValidationErrorSize) + StringSize("Lines[100].Sku".Length));
        s_result.Errors[0].Path.Should().Be("Lines[100].Sku");
    }

    [Fact]
    public void Multi_error_allocates_only_exact_array_and_Invalid()
    {
        RuleDescriptor rule = TestRules.Create("NotEmpty");

        long allocated = AllocationAssert.Measure(() =>
        {
            var collector = new ErrorCollector();
            collector.Add("A", rule);
            collector.Add("B", rule);
            collector.Add("C", rule);
            collector.Add("D", rule);
            collector.Add("E", rule);
            s_result = collector.ToResult();
        });

        allocated.Should().Be(InvalidSize + ArraySize(5, ValidationErrorSize));
        s_result.Errors.Length.Should().Be(5);
    }

    [Fact]
    public void FromBitmask_allocates_nothing_for_single_error_and_exact_array_for_multi()
    {
        RuleDescriptor rule = TestRules.Create("NotEmpty");
        ValidationError[] templates =
        [
            new("A", rule),
            new("B", rule),
            new("C", rule),
            new("D", rule),
            new("E", rule),
        ];

        long singleAllocated = AllocationAssert.Measure(() => s_result = ErrorCollector.FromBitmask(1UL << 2, templates));
        singleAllocated.Should().Be(0);
        s_result.Errors.Length.Should().Be(1);
        s_result.Errors[0].Path.Should().Be("C");

        long multiAllocated = AllocationAssert.Measure(() => s_result = ErrorCollector.FromBitmask(0b11111UL, templates));
        multiAllocated.Should().Be(InvalidSize + ArraySize(5, ValidationErrorSize));
        s_result.Errors.Length.Should().Be(5);
    }

    [Fact]
    public void Reading_an_invalid_result_allocates_nothing()
    {
        var collector = new ErrorCollector();
        collector.Add("Name", TestRules.NotEmpty);
        ValidationResult result = collector.ToResult();
        int total = 0;

        AllocationAssert.NoAllocations(() =>
        {
            total += result.IsValid ? 0 : 1;
            total += result.Errors.Length;
            total += result.Value is Invalid ? 1 : 0;
            total += result.TryGetValue(out Invalid invalid) ? invalid.Errors.Length : 0;
        });

        (total > 0).Should().BeTrue();
    }
}
