namespace Iodine.Validation.Tests.Results;

public class ResultAllocationTests
{
    private const long InvalidSize = 32;

    private const long ValidationErrorSize = 24;

    private const int InitialCapacity = 4;

    private static ValidationResult s_result;

    private static long ArraySize(int length, long elementSize) => Align(24 + (length * elementSize));

    private static long StringSize(int length) => Align(22 + (2L * length));

    private static long Align(long size) => (size + 7) & ~7L;

    private static long FirstErrorSize => InvalidSize + ArraySize(InitialCapacity, ValidationErrorSize);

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

        Assert.True(valid);
        Assert.Equal(0, count);
        Assert.NotNull(value);
    }

    [Fact]
    public void One_error_allocates_only_Invalid_and_the_errors_array()
    {
        long allocated = AllocationAssert.Measure(() =>
        {
            var collector = new ErrorCollector();
            collector.Add("Name", TestRules.NotEmpty);
            s_result = collector.ToResult();
        });

        Assert.Equal(FirstErrorSize, allocated);
        Assert.False(s_result.IsValid);
    }

    [Fact]
    public void One_nested_error_also_allocates_its_prefixed_path()
    {
        long allocated = AllocationAssert.Measure(() =>
        {
            var collector = new ErrorCollector();
            int start = collector.Count;
            collector.Add("City", TestRules.NotEmpty);
            collector.PrefixPaths(start, "Address");
            s_result = collector.ToResult();
        });

        Assert.Equal(FirstErrorSize + StringSize("Address.City".Length), allocated);
        Assert.Equal("Address.City", s_result.Errors[0].Path);
    }

    [Fact]
    public void One_indexed_error_allocates_one_path_string()
    {
        long allocated = AllocationAssert.Measure(() =>
        {
            var collector = new ErrorCollector();
            int start = collector.Count;
            collector.Add("Sku", TestRules.NotEmpty);
            collector.PrefixPaths(start, "Lines", 12);
            s_result = collector.ToResult();
        });

        Assert.Equal(FirstErrorSize + StringSize("Lines[12].Sku".Length), allocated);
        Assert.Equal("Lines[12].Sku", s_result.Errors[0].Path);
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

        Assert.True(total > 0);
    }
}
