namespace Iodine.Validation.Tests;

/// <summary>
/// Provides assertions for the zero-allocation guarantees in ADR 0019.
/// </summary>
internal static class AllocationAssert
{
    /// <summary>
    /// Asserts that <paramref name="action"/> allocates no managed memory on the current thread after warm-up.
    /// </summary>
    /// <param name="action">The action to measure.</param>
    /// <param name="warmup">The number of unmeasured runs that let tiered compilation and caches settle.</param>
    public static void NoAllocations(Action action, int warmup = 3)
    {
        long allocated = Measure(action, warmup);
        allocated.Should().Be(0, "the action must not allocate after warm-up");
    }

    /// <summary>
    /// Returns the number of bytes <paramref name="action"/> allocates on the current thread after warm-up.
    /// </summary>
    /// <param name="action">The action to measure.</param>
    /// <param name="warmup">The number of unmeasured runs that let tiered compilation and caches settle.</param>
    /// <returns>The number of bytes allocated by one measured run.</returns>
    public static long Measure(Action action, int warmup = 3)
    {
        for (int i = 0; i < warmup; i++)
        {
            action();
        }

        long before = GC.GetAllocatedBytesForCurrentThread();
        action();
        return GC.GetAllocatedBytesForCurrentThread() - before;
    }
}
