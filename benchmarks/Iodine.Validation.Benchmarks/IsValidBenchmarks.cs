using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Configs;

using Iodine.Validation.Benchmarks.Scenarios;

namespace Iodine.Validation.Benchmarks;

[MemoryDiagnoser]
[GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory)]
[CategoriesColumn]
public class IsValidBenchmarks
{
    private const string Flat = "Flat";
    private const string Nested = "Nested";

    private readonly CreateUser _user = Inputs.ValidUser();
    private readonly Order _order = Inputs.ValidOrder();
    private readonly ZaCreateUser _zeroAllocUser = ZaCreateUser.From(Inputs.ValidUser());
    private readonly ZaOrder _zeroAllocOrder = ZaOrder.From(Inputs.ValidOrder());
    private readonly DaCreateUser _dataAnnotationsUser = DaCreateUser.From(Inputs.ValidUser());
    private readonly DaOrder _dataAnnotationsOrder = DaOrder.From(Inputs.ValidOrder());

    [GlobalSetup]
    public void Setup()
    {
        bool[] verdicts =
        [
            Scenarios.HandWritten.IsValid(_user),
            CreateUserValidator.Instance.IsValid(_user),
            CreateUserValidator.Instance.Validate(_user).IsValid,
            FluentCreateUserValidator.Instance.Validate(_user).IsValid,
            ZeroAllocValidation_Validate_Flat(),
            DataAnnotations_Validate_Flat(),
            Scenarios.HandWritten.IsValid(_order),
            OrderValidator.Instance.IsValid(_order),
            OrderValidator.Instance.Validate(_order).IsValid,
            FluentOrderValidator.Instance.Validate(_order).IsValid,
            ZeroAllocValidation_Validate_Nested(),
            DataAnnotations_Validate_Nested(),
        ];

        if (Array.IndexOf(verdicts, false) >= 0)
        {
            throw new InvalidOperationException(nameof(IsValidBenchmarks) + ": every implementation must accept the valid inputs.");
        }
    }

    [Benchmark(Baseline = true)]
    [BenchmarkCategory(Flat)]
    public bool HandWritten_Flat() => Scenarios.HandWritten.IsValid(_user);

    [Benchmark]
    [BenchmarkCategory(Flat)]
    public bool Iodine_IsValid_Flat() => CreateUserValidator.Instance.IsValid(_user);

    [Benchmark]
    [BenchmarkCategory(Flat)]
    public bool Iodine_Validate_Flat() => CreateUserValidator.Instance.Validate(_user).IsValid;

    [Benchmark]
    [BenchmarkCategory(Flat)]
    public bool FluentValidation_Validate_Flat() => FluentCreateUserValidator.Instance.Validate(_user).IsValid;

    [Benchmark]
    [BenchmarkCategory(Flat)]
    public bool ZeroAllocValidation_Validate_Flat() => Competitors.ZeroAllocCreateUser.Validate(_zeroAllocUser).IsValid;

    [Benchmark]
    [BenchmarkCategory(Flat)]
    public bool DataAnnotations_Validate_Flat() =>
        DataAnnotationsValidation.ErrorCount(DataAnnotationsValidation.Validate(DataAnnotationsValidation.CreateUser, _dataAnnotationsUser)) == 0;

    [Benchmark(Baseline = true)]
    [BenchmarkCategory(Nested)]
    public bool HandWritten_Nested() => Scenarios.HandWritten.IsValid(_order);

    [Benchmark]
    [BenchmarkCategory(Nested)]
    public bool Iodine_IsValid_Nested() => OrderValidator.Instance.IsValid(_order);

    [Benchmark]
    [BenchmarkCategory(Nested)]
    public bool Iodine_Validate_Nested() => OrderValidator.Instance.Validate(_order).IsValid;

    [Benchmark]
    [BenchmarkCategory(Nested)]
    public bool FluentValidation_Validate_Nested() => FluentOrderValidator.Instance.Validate(_order).IsValid;

    [Benchmark]
    [BenchmarkCategory(Nested)]
    public bool ZeroAllocValidation_Validate_Nested() => Competitors.ZeroAllocOrder.Validate(_zeroAllocOrder).IsValid;

    [Benchmark]
    [BenchmarkCategory(Nested)]
    public bool DataAnnotations_Validate_Nested() =>
        DataAnnotationsValidation.ErrorCount(DataAnnotationsValidation.Validate(DataAnnotationsValidation.Order, _dataAnnotationsOrder)) == 0;
}
