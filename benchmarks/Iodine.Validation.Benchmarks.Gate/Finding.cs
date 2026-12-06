namespace Iodine.Validation.Benchmarks.Gate;

/// <summary>
/// The gate's verdict on one benchmark, with the numbers behind it.
/// </summary>
/// <param name="Key">The <c>Type.Method</c> key.</param>
/// <param name="Verdict">The verdict.</param>
/// <param name="BaselineRatio">The baseline's time over its hand-written reference, or <see cref="double.NaN"/> for a new benchmark.</param>
/// <param name="Ratios">This benchmark's time over its hand-written reference in each run that measured it.</param>
/// <param name="BaselineAllocatedBytes">The baseline's bytes allocated per operation, or -1 for a new benchmark.</param>
/// <param name="AllocatedBytes">The most bytes allocated per operation in any run, or -1 when no run measured it.</param>
/// <param name="Reason">A human-readable explanation.</param>
public sealed record Finding(
    string Key,
    Verdict Verdict,
    double BaselineRatio,
    IReadOnlyList<double> Ratios,
    long BaselineAllocatedBytes,
    long AllocatedBytes,
    string Reason)
{
    /// <summary>
    /// Gets a value indicating whether this finding fails the gate.
    /// </summary>
    public bool Fails => Verdict is Verdict.Regression or Verdict.Missing;
}
