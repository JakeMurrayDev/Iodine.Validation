using BenchmarkDotNet.Attributes;

using Iodine.Validation.Benchmarks.Scenarios;

using Microsoft.Extensions.Validation;

using FluentResult = FluentValidation.Results.ValidationResult;
using ZeroAllocResult = ZeroAlloc.Validation.ValidationResult;

namespace Iodine.Validation.Benchmarks;

[MemoryDiagnoser]
public class FlatValidBenchmarks
{
    private readonly CreateUser _value = Inputs.ValidUser();
    private readonly ZaCreateUser _zeroAllocValue = ZaCreateUser.From(Inputs.ValidUser());
    private readonly DaCreateUser _dataAnnotationsValue = DaCreateUser.From(Inputs.ValidUser());

    [GlobalSetup]
    public void Setup() => Agreement.RequireErrorCounts(
        nameof(FlatValidBenchmarks),
        0,
        ("hand-written", Scenarios.HandWritten.Validate(_value).ErrorCount),
        ("Iodine", CreateUserValidator.Instance.Validate(_value).Errors.Length),
        ("FluentValidation", FluentCreateUserValidator.Instance.Validate(_value).Errors.Count),
        ("ZeroAlloc.Validation", Competitors.ZeroAllocCreateUser.Validate(_zeroAllocValue).Failures.Length),
        ("DataAnnotations", DataAnnotationsValidation.ErrorCount(DataAnnotationsValidation.Validate(DataAnnotationsValidation.CreateUser, _dataAnnotationsValue))));

    [Benchmark(Baseline = true)]
    public HandWrittenResult HandWritten() => Scenarios.HandWritten.Validate(_value);

    [Benchmark]
    public ValidationResult Iodine() => CreateUserValidator.Instance.Validate(_value);

    [Benchmark]
    public FluentResult FluentValidation() => FluentCreateUserValidator.Instance.Validate(_value);

    [Benchmark]
    public ZeroAllocResult ZeroAllocValidation() => Competitors.ZeroAllocCreateUser.Validate(_zeroAllocValue);

    [Benchmark]
    public ValidateContext DataAnnotations() => DataAnnotationsValidation.Validate(DataAnnotationsValidation.CreateUser, _dataAnnotationsValue);
}
