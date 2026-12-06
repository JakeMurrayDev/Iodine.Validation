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

        (allocated >= 64).Should().BeTrue();
    }

    [Fact]
    public void Fails_when_code_allocates()
    {
        FluentActions.Invoking(() => AllocationAssert.NoAllocations(() => s_sink = new byte[64])).Should().Throw<Exception>();
    }
}
