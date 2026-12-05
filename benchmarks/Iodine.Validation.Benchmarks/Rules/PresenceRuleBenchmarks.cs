using BenchmarkDotNet.Attributes;

namespace Iodine.Validation.Benchmarks.Rules;

[MemoryDiagnoser]
public class PresenceRuleBenchmarks
{
    private readonly string? _text = "someone@example.com";
    private readonly string? _missing = null;
    private readonly List<int> _list = [1, 2, 3];
    private readonly int[] _empty = [];
    private readonly Guid _id = Guid.NewGuid();
    private readonly int? _quantity = 3;

    [Benchmark]
    public bool NotNull() => PresenceRules.NotNull(_text);

    [Benchmark]
    public bool Null() => PresenceRules.Null(_missing);

    [Benchmark]
    public bool NotEmptyString() => PresenceRules.NotEmpty(_text);

    [Benchmark]
    public bool NotEmptyCollection() => PresenceRules.NotEmpty(_list);

    [Benchmark]
    public bool NotEmptyValue() => PresenceRules.NotEmpty(_id);

    [Benchmark]
    public bool NotEmptyNullableValue() => PresenceRules.NotEmpty(_quantity);

    [Benchmark]
    public bool EmptyString() => PresenceRules.Empty(_missing);

    [Benchmark]
    public bool EmptyCollection() => PresenceRules.Empty(_empty);

    [Benchmark]
    public bool EmptyValue() => PresenceRules.Empty(0);
}
