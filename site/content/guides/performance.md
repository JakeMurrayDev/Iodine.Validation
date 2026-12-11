# Performance

Iodine.Validation aims to match a hand-written `if` chain and to allocate nothing on valid input, and both are checked by tests and a benchmark gate rather than by promise.

## Benchmarks

Mean time and bytes allocated per call, with the same rules in every column:

| Scenario | Hand-written `if`s | **Iodine.Validation** | ZeroAlloc.Validation 3.0 | FluentValidation 12.1 | DataAnnotations (M.E.Validation 11.0) |
|---|---:|---:|---:|---:|---:|
| Flat, valid | 3.85 ns, 0 B | **3.86 ns, 0 B** | 3.90 ns, 0 B | 118.3 ns, 696 B | 254.8 ns, 1,328 B |
| Flat, invalid (4 errors) | 22.74 ns, 216 B | **19.60 ns, 152 B** | 18.96 ns, 152 B | 1,572.7 ns, 8,936 B | 626.7 ns, 2,912 B |
| Nested + 5-item collection, valid | 15.13 ns, 0 B | **15.40 ns, 0 B** | 23.77 ns, 0 B | 1,259.2 ns, 5,824 B | 1,659.8 ns, 9,688 B |
| Flat, `IsValid` | 3.47 ns, 0 B | **3.64 ns, 0 B** | 4.29 ns, 0 B ¹ | 127.7 ns, 696 B ¹ | 251.3 ns, 1,328 B ¹ |
| Nested, `IsValid` | 14.28 ns, 0 B | **14.63 ns, 0 B** | 25.87 ns, 0 B ¹ | 1,251.5 ns, 5,824 B ¹ | 1,698.9 ns, 9,688 B ¹ |
| Flat + 1 async rule, `IsValidAsync`, completing synchronously | 7.10 ns, 0 B | **15.41 ns, 0 B** | – | 211.7 ns, 768 B ¹ | – |

¹ No short-circuiting `IsValid`; measured as `Validate` plus an error check.

Measured on an Apple M5 Pro (Arm64), macOS 27.2, .NET 11.0.0, BenchmarkDotNet 0.16.0-preview.2, default job, idle machine, 2026-12-08. Absolute numbers depend on the machine; the ratios to the hand-written column are what carry over.

## The scenarios

- **Flat**: `CreateUser(Name, Email, Password, Age)` with seven rules: `NotEmpty` and `MaximumLength(50)` on the name, `NotEmpty` and `EmailAddress` on the email, `NotEmpty` and `MinimumLength(8)` on the password, `InclusiveBetween(18, 120)` on the age.
- **Flat, invalid**: one rule fails per property, four errors.
- **Nested**: an order with a customer, an email, a total, a shipping address with its own validator, and five lines, each with its own validator.
- **Async**: the flat model plus one async rule whose check returns a completed `ValueTask<bool>`.

Every implementation stops at the first failing rule of a property, and each benchmark class checks at setup that all implementations report the same number of errors.

## What the numbers say

- **0 bytes on valid input** for `Validate`, `IsValid`, `ValidateAsync` and `IsValidAsync`, flat and nested with a collection.
- **Within 1.2× of the hand-written code** in every synchronous scenario, between 0.86× and 1.16×.
- **Faster than hand-written on invalid input** (0.86×) with fewer bytes (152 B against 216 B), because errors are structs in one array that point to shared rule descriptors.
- **Async completing synchronously is not yet within target.** `IsValidAsync` is about 2.2× and `ValidateAsync` about 2.7× the hand-written `async` method, roughly 8 to 12 ns more, with no allocation.

## Guarantees

| Guarantee | How it's enforced |
|---|---|
| `Validate` and `IsValid` allocate 0 bytes on valid input, including nested objects and collections. | Unit tests measure allocations with `GC.GetAllocatedBytesForCurrentThread()`. |
| The failure path allocates only the result's issues, plus nested or indexed path strings, plus attempted values you opted into. | Unit tests assert exact byte counts on fixed scenarios. |
| `ValidateAsync` and `IsValidAsync` allocate nothing on valid input when async rules complete synchronously, in Release builds. | Allocation tests in an optimized test project. |
| Repeated `FormatMessage` calls allocate nothing after the first. Lookups by path allocate nothing. | Allocation tests, including concurrent formatting. |
| Everything works under NativeAOT and trimming. | Two sample apps are published with NativeAOT in CI, with trim and AOT warnings as errors. |
| Performance doesn't regress. | A regression gate in CI, described below. |

## Documented exceptions

A few rules or shapes allocate on valid input. They are called out in their documentation:

- `Url` parses the string into a `Uri`.
- `Unique` on more than 32 elements uses a `HashSet<T>`.
- `NotEmpty`, `Empty`, counts and `Unique` on a sequence that isn't an array, list or other counted collection may allocate its enumerator.
- `RuleForEach` over a plain `IEnumerable<T>` whose enumerator is a class allocates that enumerator.
- A non-empty protobuf `MapField` allocates one enumerator per validation. See [Protobuf](/guides/protobuf).
- `StopOnFirstFailure` with a parallel async scope allocates a linked `CancellationTokenSource`.

Arrays, `List<T>`, `Dictionary<TKey, TValue>` and protobuf repeated fields are walked without allocation.

## The regression gate

CI runs the benchmarks nightly, on demand, and on pull requests labeled `benchmarks`, and compares them with a committed baseline:

- **Time**: each Iodine benchmark's median is divided by the median of its hand-written reference from the same run. That ratio cancels out most of the machine and runtime differences, so one baseline serves both a laptop and a CI runner. A run fails when the ratio is more than 10% above the baseline and the excess is at least 0.5 ns.
- **Noise**: a slowdown seen once is only a suspect. CI reruns the suspects and fails only if the slowdown repeats.
- **Allocations**: bytes per operation are deterministic, so any increase fails at once.
- **Renames**: a benchmark missing from a run fails, so nothing can drop out of the gate unnoticed.

The generator itself is tested for incremental caching, so unrelated edits don't regenerate validators.

## Reproduce

From the repository root:

```bash
dotnet run -c Release --project benchmarks/Iodine.Validation.Benchmarks -- \
  --filter '*FlatValidBenchmarks*' '*FlatInvalidBenchmarks*' '*NestedValidBenchmarks*' '*IsValidBenchmarks*' '*AsyncBenchmarks*' \
  --exporters json github
```

Reports are written to `BenchmarkDotNet.Artifacts/results/`.

## Related decision records

- [0019: Performance guarantees and enforcement](/adr/0019-performance-guarantees)
- [0033: Benchmark comparisons and the regression gate](/adr/0033-benchmark-comparisons-and-regression-gate)
- [0037: Cached messages and span formatting](/adr/0037-cached-messages-and-span-formatting)
- [0038: Allocation-free lookups by path](/adr/0038-allocation-free-path-lookups)
