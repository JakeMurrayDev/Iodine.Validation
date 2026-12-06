using BenchmarkDotNet.Attributes;

namespace Iodine.Validation.Benchmarks.Rules;

[MemoryDiagnoser]
public class CollectionAndSetRuleBenchmarks
{
    private static readonly string[] AllowedCurrencies = ["EUR", "GBP", "USD"];
    private static readonly string[] ReservedNames = ["admin", "root", "system"];

    private readonly List<string> _tags = ["new", "sale", "featured", "summer"];
    private readonly int[] _ids = [3, 1, 4, 5, 9, 2, 6, 8, 7, 10, 11, 12, 13, 14, 15, 16];
    private readonly Line[] _lines = [new("A-1", 1), new("B-2", 3), new("C-3", 2), new("D-4", 5)];
    private readonly string _currency = "GBP";
    private readonly string _userName = "someone";

    [Benchmark]
    public bool MinCount() => CollectionRules.MinCount(_tags, 1);

    [Benchmark]
    public bool MaxCount() => CollectionRules.MaxCount(_tags, 10);

    [Benchmark]
    public bool Count() => CollectionRules.Count(_ids, 1, 100);

    [Benchmark]
    public bool Unique() => CollectionRules.Unique(_ids);

    [Benchmark]
    public bool UniqueList() => CollectionRules.Unique(_tags);

    [Benchmark]
    public bool UniqueByKey() => CollectionRules.Unique(_lines, static line => line.Sku);

    [Benchmark]
    public bool In() => SetRules.In(_currency, AllowedCurrencies);

    [Benchmark]
    public bool NotIn() => SetRules.NotIn(_userName, ReservedNames);

    private sealed record Line(string Sku, int Quantity);
}
