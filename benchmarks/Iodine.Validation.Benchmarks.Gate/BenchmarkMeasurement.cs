namespace Iodine.Validation.Benchmarks.Gate;

/// <summary>
/// One benchmark row of a BenchmarkDotNet run.
/// </summary>
/// <param name="Type">The benchmark class name, such as <c>FlatValidBenchmarks</c>.</param>
/// <param name="Method">The benchmark method name, such as <c>Iodine</c>.</param>
/// <param name="MedianNanoseconds">The median time per operation.</param>
/// <param name="AllocatedBytes">The bytes allocated per operation.</param>
public sealed record BenchmarkMeasurement(string Type, string Method, double MedianNanoseconds, long AllocatedBytes)
{
    /// <summary>
    /// Gets the <c>Type.Method</c> key that identifies the benchmark across runs.
    /// </summary>
    public string Key => Type + "." + Method;
}
