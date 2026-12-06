using BenchmarkDotNet.Attributes;

using Iodine.Validation.Benchmarks.Scenarios;

namespace Iodine.Validation.Benchmarks;

[MemoryDiagnoser]
public class AsyncBenchmarks
{
    private readonly CreateUser _user = Inputs.ValidUser();

    [GlobalSetup]
    public void Setup()
    {
        bool[] verdicts =
        [
            HandWrittenAsync.IsValidAsync(_user, CancellationToken.None).AsTask().GetAwaiter().GetResult(),
            AsyncCreateUserValidator.Instance.IsValidAsync(_user).AsTask().GetAwaiter().GetResult(),
            AsyncCreateUserValidator.Instance.ValidateAsync(_user).AsTask().GetAwaiter().GetResult().IsValid,
            FluentAsyncCreateUserValidator.Instance.ValidateAsync(_user).GetAwaiter().GetResult().IsValid,
        ];

        if (Array.IndexOf(verdicts, false) >= 0)
        {
            throw new InvalidOperationException(nameof(AsyncBenchmarks) + ": every implementation must accept the valid input.");
        }
    }

    [Benchmark(Baseline = true)]
    public ValueTask<bool> HandWritten_CompletingSynchronously() => HandWrittenAsync.IsValidAsync(_user, CancellationToken.None);

    [Benchmark]
    public ValueTask<bool> Iodine_IsValidAsync_CompletingSynchronously() => AsyncCreateUserValidator.Instance.IsValidAsync(_user);

    [Benchmark]
    public async ValueTask<bool> Iodine_ValidateAsync_CompletingSynchronously() => (await AsyncCreateUserValidator.Instance.ValidateAsync(_user).ConfigureAwait(false)).IsValid;

    [Benchmark]
    public async Task<bool> FluentValidation_ValidateAsync() => (await FluentAsyncCreateUserValidator.Instance.ValidateAsync(_user).ConfigureAwait(false)).IsValid;
}
