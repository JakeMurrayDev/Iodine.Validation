using BenchmarkDotNet.Attributes;

namespace Iodine.Validation.Benchmarks.Rules;

public enum OrderStatus
{
    Pending,
    Paid,
    Shipped,
}

[MemoryDiagnoser]
public class EnumAndNumberRuleBenchmarks
{
    private readonly OrderStatus _status = OrderStatus.Paid;
    private readonly decimal _amount = 1234.56m;
    private readonly decimal _padded = 12.50m;

    [Benchmark]
    public bool IsInEnum() => EnumRules.IsInEnum(_status);

    [Benchmark]
    public bool IsEnumName() => EnumRules.IsEnumName<OrderStatus>("Shipped");

    [Benchmark]
    public bool IsEnumNameIgnoringCase() => EnumRules.IsEnumName<OrderStatus>("shipped", caseSensitive: false);

    [Benchmark]
    public bool PrecisionScale() => NumberRules.PrecisionScale(_amount, 8, 2, false);

    [Benchmark]
    public bool PrecisionScaleIgnoringTrailingZeros() => NumberRules.PrecisionScale(_padded, 4, 1, true);
}
