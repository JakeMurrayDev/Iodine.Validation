using BenchmarkDotNet.Attributes;

using Iodine.Validation.Benchmarks.Scenarios;

using Microsoft.Extensions.Validation;

using FluentResult = FluentValidation.Results.ValidationResult;
using ZeroAllocResult = ZeroAlloc.Validation.ValidationResult;

namespace Iodine.Validation.Benchmarks;

[MemoryDiagnoser]
public class NestedInvalidBenchmarks
{
    private readonly Order _value = Inputs.InvalidOrder();
    private readonly ZaOrder _zeroAllocValue = ZaOrder.From(Inputs.InvalidOrder());
    private readonly DaOrder _dataAnnotationsValue = DaOrder.From(Inputs.InvalidOrder());

    [GlobalSetup]
    public void Setup()
    {
        RequireAgreement();
        Agreement.RequireSameFields(
            nameof(NestedInvalidBenchmarks),
            OrderValidator.Instance.Validate(_value).Errors.ToArray().Select(e => e.Path),
            DataAnnotationsValidation.Validate(DataAnnotationsValidation.Order, _dataAnnotationsValue).ValidationErrors?.Keys ?? []);
    }

    private void RequireAgreement() => Agreement.RequireErrorCounts(
        nameof(NestedInvalidBenchmarks),
        Inputs.InvalidOrderErrorCount,
        ("hand-written", Scenarios.HandWritten.Validate(_value).ErrorCount),
        ("Iodine", OrderValidator.Instance.Validate(_value).Errors.Length),
        ("FluentValidation", FluentOrderValidator.Instance.Validate(_value).Errors.Count),
        ("ZeroAlloc.Validation", Competitors.ZeroAllocOrder.Validate(_zeroAllocValue).Failures.Length),
        ("DataAnnotations", DataAnnotationsValidation.ErrorCount(DataAnnotationsValidation.Validate(DataAnnotationsValidation.Order, _dataAnnotationsValue))));

    [Benchmark(Baseline = true)]
    public HandWrittenResult HandWritten() => Scenarios.HandWritten.Validate(_value);

    [Benchmark]
    public ValidationResult Iodine() => OrderValidator.Instance.Validate(_value);

    [Benchmark]
    public FluentResult FluentValidation() => FluentOrderValidator.Instance.Validate(_value);

    [Benchmark]
    public ZeroAllocResult ZeroAllocValidation() => Competitors.ZeroAllocOrder.Validate(_zeroAllocValue);

    [Benchmark]
    public ValidateContext DataAnnotations() => DataAnnotationsValidation.Validate(DataAnnotationsValidation.Order, _dataAnnotationsValue);
}
