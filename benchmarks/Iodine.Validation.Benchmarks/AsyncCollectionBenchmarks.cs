using BenchmarkDotNet.Attributes;

using Iodine.Validation.Benchmarks.Scenarios;

namespace Iodine.Validation.Benchmarks;

[MemoryDiagnoser]
public class AsyncCollectionBenchmarks
{
    private Order _order = null!;

    [Params(5, 10_000)]
    public int Lines { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        var lines = new List<OrderLine>(Lines);
        for (int i = 0; i < Lines; i++)
        {
            lines.Add(new OrderLine("ABC123", 1 + (i % 9)));
        }

        _order = Inputs.ValidOrder() with { Lines = lines };
        if (!AsyncOrderValidator.Instance.ValidateAsync(_order).AsTask().GetAwaiter().GetResult().IsValid)
        {
            throw new InvalidOperationException(nameof(AsyncCollectionBenchmarks) + ": the order must be valid.");
        }
    }

    [Benchmark]
    public async ValueTask<bool> Iodine_ValidateAsync_RuleForEach() => (await AsyncOrderValidator.Instance.ValidateAsync(_order).ConfigureAwait(false)).IsValid;
}
