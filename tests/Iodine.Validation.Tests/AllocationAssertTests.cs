namespace Iodine.Validation.Tests;

public class AllocationAssertTests
{
    private static object? s_sink;

    [Fact]
    public void Passes_for_code_that_does_not_allocate()
    {
        int total = 0;

        AllocationAssert.NoAllocations(() => total += 1);
    }

    [Fact]
    public void Detects_allocations()
    {
        long allocated = AllocationAssert.Measure(() => s_sink = new byte[64]);

        Assert.True(allocated >= 64);
    }

    [Fact]
    public void Fails_when_code_allocates()
    {
        Assert.ThrowsAny<Exception>(() => AllocationAssert.NoAllocations(() => s_sink = new byte[64]));
    }
}
