# Performance guarantees

Iodine.Validation aims to match a hand-written `if` chain and to allocate nothing on valid input, and both are checked by tests and a benchmark gate rather than by promise.

## Benchmarks

On the benchmark machine, validating a valid flat object takes about 3.9 ns and allocates nothing, the same as a hand-written `if` chain; FluentValidation 12 takes about 118 ns and 696 bytes. [Benchmarks](/benchmarks) has the scenarios, the full tables for every library, what the numbers show (including where async is not yet within target) and how to reproduce them. Absolute numbers depend on the machine; the ratios to the hand-written code are what carry over.

## Guarantees

| Guarantee | How it's enforced |
|---|---|
| `Validate` and `IsValid` allocate 0 bytes on valid input, including nested objects and collections. | Unit tests measure allocations with `GC.GetAllocatedBytesForCurrentThread()`. |
| The failure path allocates only the result's issues, plus nested or indexed path strings, plus attempted values you opted into. | Unit tests assert exact byte counts on fixed scenarios. |
| `ValidateAsync` and `IsValidAsync` allocate nothing on valid input when async rules complete synchronously, in Release builds. | Allocation tests in an optimized test project. |
| Repeated `FormatMessage` calls reuse a cached message under [the conditions listed in Messages and severity](/guides/messages-and-severity#formatting-messages). Lookups by path allocate nothing. | Allocation tests, including concurrent formatting. |
| Everything works under NativeAOT and trimming. | Two sample apps are published with NativeAOT in CI, with trim and AOT warnings as errors. |
| Performance doesn't regress. | A [regression gate](/benchmarks#regression-gate). CI fails on any new allocation and reports timing; timing is gated on the machine the baseline was recorded on. |
| Unrelated edits don't regenerate validators. | Generator tests assert that pipeline steps are cached. |

## Documented exceptions

A few rules or shapes allocate on valid input. They are called out in their documentation:

- `Url` parses the string into a `Uri`.
- `Unique` on more than 32 elements uses a `HashSet<T>`.
- `NotEmpty`, `Empty`, counts and `Unique` on a sequence that isn't an array, list or other counted collection may allocate its enumerator.
- `RuleForEach` over a plain `IEnumerable<T>` whose enumerator is a class allocates that enumerator.
- A non-empty protobuf `MapField` allocates one enumerator per validation. See [Protobuf](/guides/protobuf).
- `StopOnFirstFailure` with a parallel async scope allocates a linked `CancellationTokenSource`.

Arrays, `List<T>`, `Dictionary<TKey, TValue>` and protobuf repeated fields are walked without allocation.

## Related decision records

- [0019: Performance guarantees and enforcement](/adr/0019-performance-guarantees)
- [0033: Benchmark comparisons and the regression gate](/adr/0033-benchmark-comparisons-and-regression-gate)
- [0037: Cached messages and span formatting](/adr/0037-cached-messages-and-span-formatting)
- [0038: Allocation-free lookups by path](/adr/0038-allocation-free-path-lookups)
- [0041: Benchmark timing is report-only on hosted CI runners](/adr/0041-report-only-benchmark-timing-on-ci)
