using BenchmarkDotNet.Attributes;

using Iodine.Validation.Benchmarks.Scenarios;

using FluentResult = FluentValidation.Results.ValidationResult;

namespace Iodine.Validation.Benchmarks;

[MemoryDiagnoser]
public class FlatInvalidBenchmarks
{
    private readonly CreateUser _user = Inputs.InvalidUser();

    [GlobalSetup]
    public void Setup() => Agreement.RequireErrorCounts(
        nameof(FlatInvalidBenchmarks),
        Inputs.InvalidUserErrorCount,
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
