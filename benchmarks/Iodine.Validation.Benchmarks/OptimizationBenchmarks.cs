using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Configs;
using Iodine.Validation.Benchmarks.Baseline;
using Iodine.Validation.Benchmarks.Scenarios;

namespace Iodine.Validation.Benchmarks;

[MemoryDiagnoser]
[GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory)]
[CategoriesColumn]
public class OptimizationBenchmarks
{
    private const string ValidGraph = "ValidGraph";
    private const string SingleFailure = "SingleFailure";
    private const string MultiFailure = "MultiFailure";
    private const string NestedCollection = "NestedCollection";

    private readonly Order _validGraph = OptimizationInputs.ValidGraph();
    private readonly CustomerAccount _singleFailure = OptimizationInputs.SingleFailureAccount();
    private readonly CustomerAccount _multiFailure = OptimizationInputs.MultiFailureAccount();
    private readonly Order _nestedCollection = OptimizationInputs.InvalidNestedOrder();

    [GlobalSetup]
    public void Setup()
    {
        RequireEquivalent(
            ValidGraph,
            0,
            BaselineOrderValidator.Instance.Validate(_validGraph),
            OrderValidator.Instance.Validate(_validGraph));

        RequireEquivalent(
            SingleFailure,
            OptimizationInputs.SingleFailureErrorCount,
            BaselineCustomerAccountValidator.Instance.Validate(_singleFailure),
            CustomerAccountValidator.Instance.Validate(_singleFailure));

        RequireEquivalent(
            MultiFailure,
            OptimizationInputs.MultiFailureErrorCount,
            BaselineCustomerAccountValidator.Instance.Validate(_multiFailure),
            CustomerAccountValidator.Instance.Validate(_multiFailure));

        RequireEquivalent(
            NestedCollection,
            OptimizationInputs.NestedCollectionErrorCount,
            BaselineOrderValidator.Instance.Validate(_nestedCollection),
            OrderValidator.Instance.Validate(_nestedCollection));
    }

    [Benchmark(Baseline = true)]
    [BenchmarkCategory(ValidGraph)]
    public BaselineValidationResult Baseline_ValidGraph() =>
        BaselineOrderValidator.Instance.Validate(_validGraph);

    [Benchmark]
    [BenchmarkCategory(ValidGraph)]
    public ValidationResult Optimized_ValidGraph() =>
        OrderValidator.Instance.Validate(_validGraph);

    [Benchmark(Baseline = true)]
    [BenchmarkCategory(SingleFailure)]
    public BaselineValidationResult Baseline_SingleFailure() =>
        BaselineCustomerAccountValidator.Instance.Validate(_singleFailure);

    [Benchmark]
    [BenchmarkCategory(SingleFailure)]
    public ValidationResult Optimized_SingleFailure() =>
        CustomerAccountValidator.Instance.Validate(_singleFailure);

    [Benchmark(Baseline = true)]
    [BenchmarkCategory(MultiFailure)]
    public BaselineValidationResult Baseline_MultiFailure() =>
        BaselineCustomerAccountValidator.Instance.Validate(_multiFailure);

    [Benchmark]
    [BenchmarkCategory(MultiFailure)]
    public ValidationResult Optimized_MultiFailure() =>
        CustomerAccountValidator.Instance.Validate(_multiFailure);

    [Benchmark(Baseline = true)]
    [BenchmarkCategory(NestedCollection)]
    public BaselineValidationResult Baseline_NestedCollection() =>
        BaselineOrderValidator.Instance.Validate(_nestedCollection);

    [Benchmark]
    [BenchmarkCategory(NestedCollection)]
    public ValidationResult Optimized_NestedCollection() =>
        OrderValidator.Instance.Validate(_nestedCollection);

    private static void RequireEquivalent(
        string scenario,
        int expectedCount,
        BaselineValidationResult baseline,
        ValidationResult optimized)
    {
        if (baseline.IsValid != optimized.IsValid)
        {
            throw new InvalidOperationException(scenario + ": IsValid mismatch.");
        }

        ReadOnlySpan<BaselineValidationError> left = baseline.Errors;
        ReadOnlySpan<ValidationError> right = optimized.Errors;
        if (left.Length != expectedCount || right.Length != expectedCount)
        {
            throw new InvalidOperationException(
                scenario + ": expected " + expectedCount + " errors, got baseline=" + left.Length + ", optimized=" + right.Length + ".");
        }

        for (int i = 0; i < left.Length; i++)
        {
            if (!string.Equals(left[i].Path, right[i].Path, StringComparison.Ordinal)
                || !string.Equals(left[i].Code, right[i].Code, StringComparison.Ordinal)
                || (int)left[i].Severity != (int)right[i].Severity
                || !string.Equals(left[i].Rule.DisplayName, right[i].Rule.DisplayName, StringComparison.Ordinal)
                || !string.Equals(left[i].Rule.DefaultTemplate, right[i].Rule.DefaultTemplate, StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    scenario + ": mismatch at index " + i + " (" + left[i].Path + ":" + left[i].Code + " vs " + right[i].Path + ":" + right[i].Code + ").");
            }
        }
    }
}
