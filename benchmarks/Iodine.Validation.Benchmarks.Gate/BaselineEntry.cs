namespace Iodine.Validation.Benchmarks.Gate;

/// <summary>
/// A gated benchmark as recorded in the baseline.
/// </summary>
/// <param name="Key">The <c>Type.Method</c> key.</param>
/// <param name="MedianNanoseconds">The benchmark's median time per operation.</param>
/// <param name="ReferenceMedianNanoseconds">The median of its hand-written reference from the same run.</param>
/// <param name="AllocatedBytes">The bytes allocated per operation.</param>
public sealed record BaselineEntry(string Key, double MedianNanoseconds, double ReferenceMedianNanoseconds, long AllocatedBytes)
{
    /// <summary>
    /// Gets the median time relative to the hand-written reference.
    /// </summary>
    public double Ratio => MedianNanoseconds / ReferenceMedianNanoseconds;
}
