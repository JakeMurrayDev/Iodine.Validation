namespace Iodine.Validation.Tests;

/// <summary>Asserts the zero-allocation guarantees from ADR 0019.</summary>
internal static class AllocationAssert
{
    public static void NoAllocations(Action action, int warmup = 3)
    {
        for (int i = 0; i < warmup; i++)
        {
            action();
        }

        long before = GC.GetAllocatedBytesForCurrentThread();
        action();
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(0, allocated);
    }
}
