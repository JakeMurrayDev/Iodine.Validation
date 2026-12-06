namespace Iodine.Validation.Benchmarks.Gate.Tests;

/// <summary>
/// Builds benchmark runs and baselines for the gate tests.
/// </summary>
internal static class Runs
{
    /// <summary>
    /// Builds a run of <c>FlatValidBenchmarks</c> with a hand-written reference and an Iodine benchmark.
    /// </summary>
    /// <param name="handWritten">The reference's median in nanoseconds.</param>
    /// <param name="iodine">The Iodine benchmark's median in nanoseconds.</param>
    /// <param name="allocated">The Iodine benchmark's bytes allocated per operation.</param>
    /// <returns>The run.</returns>
    public static BenchmarkRun Flat(double handWritten, double iodine, long allocated = 0) =>
        new(
            "test machine",
            [
                new BenchmarkMeasurement("FlatValidBenchmarks", "HandWritten", handWritten, 0),
                new BenchmarkMeasurement("FlatValidBenchmarks", "Iodine", iodine, allocated),
                new BenchmarkMeasurement("FlatValidBenchmarks", "FluentValidation", 130, 696),
            ]);

    /// <summary>
    /// Builds a baseline from <see cref="Flat"/>.
    /// </summary>
    /// <param name="handWritten">The reference's median in nanoseconds.</param>
    /// <param name="iodine">The Iodine benchmark's median in nanoseconds.</param>
    /// <param name="allocated">The Iodine benchmark's bytes allocated per operation.</param>
    /// <returns>The baseline.</returns>
    public static Baseline FlatBaseline(double handWritten = 10, double iodine = 10, long allocated = 0) =>
        Baseline.FromRun(Flat(handWritten, iodine, allocated), "Iodine");
}
