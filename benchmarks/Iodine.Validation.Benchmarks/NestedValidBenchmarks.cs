using BenchmarkDotNet.Attributes;

using Iodine.Validation.Benchmarks.Scenarios;

using FluentResult = FluentValidation.Results.ValidationResult;

namespace Iodine.Validation.Benchmarks;

[MemoryDiagnoser]
public class NestedValidBenchmarks
{
    private readonly Order _order = Inputs.ValidOrder();

    [GlobalSetup]
    public void Setup() => Agreement.RequireErrorCounts(
        nameof(NestedValidBenchmarks),
        0,
        Scenarios.HandWritten.Validate(_order).ErrorCount,
        OrderValidator.Instance.Validate(_order).Errors.Length,
        FluentOrderValidator.Instance.Validate(_order).Errors.Count);

    [Benchmark(Baseline = true)]
    public HandWrittenResult HandWritten() => Scenarios.HandWritten.Validate(_order);

    [Benchmark]
    public ValidationResult Iodine() => OrderValidator.Instance.Validate(_order);

    [Benchmark]
    public FluentResult FluentValidation() => FluentOrderValidator.Instance.Validate(_order);
}
