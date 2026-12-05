using BenchmarkDotNet.Attributes;

using Iodine.Validation.Benchmarks.Scenarios;

using FluentResult = FluentValidation.Results.ValidationResult;

namespace Iodine.Validation.Benchmarks;

[MemoryDiagnoser]
public class FlatValidBenchmarks
{
    private readonly CreateUser _user = Inputs.ValidUser();

    [GlobalSetup]
    public void Setup() => Agreement.RequireErrorCounts(
        nameof(FlatValidBenchmarks),
        0,
        Scenarios.HandWritten.Validate(_user).ErrorCount,
        CreateUserValidator.Instance.Validate(_user).Errors.Length,
        FluentCreateUserValidator.Instance.Validate(_user).Errors.Count);

    [Benchmark(Baseline = true)]
    public HandWrittenResult HandWritten() => Scenarios.HandWritten.Validate(_user);

    [Benchmark]
    public ValidationResult Iodine() => CreateUserValidator.Instance.Validate(_user);

    [Benchmark]
    public FluentResult FluentValidation() => FluentCreateUserValidator.Instance.Validate(_user);
}
