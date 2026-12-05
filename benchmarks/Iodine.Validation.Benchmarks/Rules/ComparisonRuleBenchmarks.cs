using BenchmarkDotNet.Attributes;

namespace Iodine.Validation.Benchmarks.Rules;

[MemoryDiagnoser]
public class ComparisonRuleBenchmarks
{
    private readonly int _age = 30;
    private readonly int? _quantity = 5;
    private readonly decimal _price = 19.99m;
    private readonly DateOnly _start = new(2026, 1, 1);
    private readonly DateOnly _end = new(2026, 12, 31);
    private readonly string _password = "correct horse battery staple";
    private readonly string _confirmation = "correct horse battery staple";

    [Benchmark]
    public bool Equal() => ComparisonRules.Equal(_password, _confirmation);

    [Benchmark]
    public bool NotEqual() => ComparisonRules.NotEqual(_start, _end);

    [Benchmark]
    public bool LessThan() => ComparisonRules.LessThan(_start, _end);

    [Benchmark]
    public bool LessThanOrEqual() => ComparisonRules.LessThanOrEqual(_price, 100m);

    [Benchmark]
    public bool GreaterThan() => ComparisonRules.GreaterThan(_end, _start);

    [Benchmark]
    public bool GreaterThanNullable() => ComparisonRules.GreaterThan(_quantity, 0);

    [Benchmark]
    public bool GreaterThanOrEqual() => ComparisonRules.GreaterThanOrEqual(_age, 18);

    [Benchmark]
    public bool InclusiveBetween() => ComparisonRules.InclusiveBetween(_age, 18, 120);

    [Benchmark]
    public bool ExclusiveBetween() => ComparisonRules.ExclusiveBetween(_price, 0m, 1000m);
}
