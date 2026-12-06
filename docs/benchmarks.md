# Benchmarks

Validator-level benchmarks for the targets in [ADR 0019](adr/0019-performance-guarantees.md) and
[ADR 0033](adr/0033-benchmark-comparisons-and-regression-gate.md): every scenario runs the same rules through a
hand-written `if` chain (the baseline), Iodine.Validation, FluentValidation 12, ZeroAlloc.Validation 3 and
DataAnnotations via Microsoft.Extensions.Validation 11, with `[MemoryDiagnoser]`.

## Reproduce

Run from the repository root (BenchmarkDotNet locates the project from the working directory):

```sh
dotnet run -c Release --project benchmarks/Iodine.Validation.Benchmarks -- \
  --filter '*FlatValidBenchmarks*' '*FlatInvalidBenchmarks*' '*NestedValidBenchmarks*' '*IsValidBenchmarks*' \
  --exporters json github
```

BenchmarkDotNet 0.16.0-preview.2 is used because 0.15.8 doesn't recognise the `net11.0` runtime. Benchmarks run
out of process with the default toolchain and job. Reports land in `BenchmarkDotNet.Artifacts/results/`
(`*-report-github.md` for the tables, `*-report-full-compressed.json` for the regression gate). The per-rule
micro-benchmarks in `Rules/` are excluded by the filter.

## Scenarios

The code lives in `benchmarks/Iodine.Validation.Benchmarks/Scenarios/`.

| Scenario | Model | Rules |
|---|---|---|
| Flat | `CreateUser(Name, Email, Password, Age)` | Name `NotEmpty`, `MaximumLength(50)`; Email `NotEmpty`, `EmailAddress`; Password `NotEmpty`, `MinimumLength(8)`; Age `InclusiveBetween(18, 120)` |
| Nested | `Order(Customer, Email, Total, Shipping: Address, Lines: List<OrderLine>)` with 5 lines | Customer `NotEmpty`; Email `EmailAddress`; Total `InclusiveBetween(0, 10000)`; Shipping `NotNull` + Address validator (City `NotEmpty`, `MaximumLength(50)`; PostCode `Matches(^[0-9]{5}$)`); Lines `MinCount(1)` + each line (Sku `NotEmpty`, `Length(3, 8)`; Quantity `GreaterThan(0)`) |

- Every implementation stops at the first failing rule of a property: Iodine's default, `RuleLevelCascadeMode = Stop`
  in FluentValidation, `else if` in the hand-written code, `[StopOnFirstFailure]` in ZeroAlloc.Validation, and
  `[Required]`'s short-circuit in DataAnnotations.
- ZeroAlloc.Validation and DataAnnotations declare rules as attributes on the model, so they validate attribute-annotated
  copies of the same data (`ZeroAllocModels.cs`, `DataAnnotationsModels.cs`). The DataAnnotations equivalents are
  `[Required]`, `[MaxLength]`, `[MinLength]`, `[Length]`, `[EmailAddress]`, `[Range]` and `[RegularExpression]`.
- Iodine, FluentValidation and the hand-written code share one `[GeneratedRegex]`; ZeroAlloc.Validation compiles its
  own `Regex` from the `[Matches]` pattern and DataAnnotations caches one per `[RegularExpression]`.
- DataAnnotations runs through Microsoft.Extensions.Validation's source-generated `[ValidatableType]` metadata and the
  synchronous `IValidatableTypeInfo.Validate` added in 11.0, with a new `ValidateContext` per call, as the API requires.
- The hand-written `Validate` returns a lazily created `List` of `(Path, Code)` errors, so it allocates only on failure,
  like Iodine.
- Each class's `[GlobalSetup]` checks that all five implementations agree (0 errors on valid input, 4 on the invalid
  user) and throws if they don't.
- `FlatInvalidBenchmarks` uses `CreateUser("", "nope", "short", 10)`: exactly one rule fails per property, 4 errors.
- `IsValidBenchmarks` compares Iodine's short-circuiting `IsValid` with `Validate(...).IsValid` on valid input. The
  other libraries have no short-circuiting equivalent, so they are measured with `Validate` and an error check.
- The async-completing-synchronously scenario from ADR 0019 is added with async validation (ADR 0018).

## Results

**Provisional:** measured while other builds were running on the machine (load average 2–5 on 18 cores). Ratios are
stable between runs to within a few percent; absolute times may drop slightly on an idle machine. `Ratio` is the mean
over the hand-written row's mean.

```
BenchmarkDotNet v0.16.0-preview.2, macOS 27.2.1 (26B131) [Darwin 27.2.0]
Apple M5 Pro, 1 CPU, 18 logical and 18 physical cores
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a
  DefaultJob : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a
Default job, out of process, 2026-12-06
```

### Flat, valid (`FlatValidBenchmarks`)

| Method | Mean | StdDev | Median | Ratio | Allocated |
|---|---:|---:|---:|---:|---:|
| HandWritten | 3.965 ns | 0.127 ns | 3.917 ns | 1.00 | - |
| Iodine | 3.878 ns | 0.031 ns | 3.875 ns | 0.98 | - |
| FluentValidation | 116.6 ns | 0.388 ns | 116.6 ns | 29.40 | 696 B |
| ZeroAllocValidation | 3.954 ns | 0.004 ns | 3.953 ns | 1.00 | - |
| DataAnnotations | 280.7 ns | 1.041 ns | 280.4 ns | 70.78 | 1,488 B |

### Flat, invalid (`FlatInvalidBenchmarks`, 4 errors)

| Method | Mean | StdDev | Median | Ratio | Allocated |
|---|---:|---:|---:|---:|---:|
| HandWritten | 23.48 ns | 0.112 ns | 23.46 ns | 1.00 | 216 B |
| Iodine | 19.64 ns | 0.063 ns | 19.65 ns | 0.84 | 152 B |
| FluentValidation | 1,607.3 ns | 2.629 ns | 1,607.5 ns | 68.45 | 8,936 B |
| ZeroAllocValidation | 19.23 ns | 0.070 ns | 19.21 ns | 0.82 | 152 B |
| DataAnnotations | 622.1 ns | 1.261 ns | 621.8 ns | 26.49 | 3,032 B |

### Nested object + collection, valid (`NestedValidBenchmarks`)

| Method | Mean | StdDev | Median | Ratio | Allocated |
|---|---:|---:|---:|---:|---:|
| HandWritten | 15.03 ns | 0.234 ns | 14.90 ns | 1.00 | - |
| Iodine | 16.36 ns | 0.783 ns | 15.93 ns | 1.09 | - |
| FluentValidation | 1,266.9 ns | 3.723 ns | 1,267.8 ns | 84.30 | 5,824 B |
| ZeroAllocValidation | 25.77 ns | 0.720 ns | 25.69 ns | 1.71 | - |
| DataAnnotations | 1,713.2 ns | 5.103 ns | 1,714.2 ns | 113.99 | 9,688 B |

### `IsValid` vs `Validate`, valid (`IsValidBenchmarks`)

The first group is the flat model, the second the nested one.

| Method | Mean | StdDev | Median | Ratio | Allocated |
|---|---:|---:|---:|---:|---:|
| HandWritten_Flat | 3.554 ns | 0.011 ns | 3.553 ns | 1.00 | - |
| Iodine_IsValid_Flat | 3.732 ns | 0.011 ns | 3.737 ns | 1.05 | - |
| Iodine_Validate_Flat | 3.921 ns | 0.007 ns | 3.921 ns | 1.10 | - |
| FluentValidation_Validate_Flat | 125.0 ns | 0.536 ns | 124.8 ns | 35.18 | 696 B |
| ZeroAllocValidation_Validate_Flat | 4.096 ns | 0.012 ns | 4.093 ns | 1.15 | - |
| DataAnnotations_Validate_Flat | 252.4 ns | 2.838 ns | 252.8 ns | 71.02 | 1,328 B |
| HandWritten_Nested | 14.35 ns | 0.072 ns | 14.37 ns | 1.00 | - |
| Iodine_IsValid_Nested | 14.79 ns | 0.011 ns | 14.79 ns | 1.03 | - |
| Iodine_Validate_Nested | 15.66 ns | 0.045 ns | 15.66 ns | 1.09 | - |
| FluentValidation_Validate_Nested | 1,281.2 ns | 8.284 ns | 1,281.2 ns | 89.27 | 5,824 B |
| ZeroAllocValidation_Validate_Nested | 24.85 ns | 0.644 ns | 24.84 ns | 1.73 | - |
| DataAnnotations_Validate_Nested | 1,626.1 ns | 6.569 ns | 1,626.7 ns | 113.30 | 9,048 B |

## Conclusions

- **0 B on valid input: met** for `Validate` and `IsValid`, flat and nested with a collection.
- **Within 1.2× of the hand-written baseline: met in every scenario** (0.84–1.10×).
- **Invalid input:** Iodine is faster than the hand-written baseline (0.84×) and allocates less (152 B vs 216 B),
  because errors are structs in one array that reference per-call-site descriptors.
- **ZeroAlloc.Validation** matches Iodine on the flat model (both at the hand-written baseline, both 0 B valid and
  152 B invalid) and is about 1.7× the baseline on the nested model, against Iodine's 1.1×; it has no short-circuiting
  `IsValid`.
- **DataAnnotations** (Microsoft.Extensions.Validation) is 70–115× slower than the baseline and allocates on every
  call: 1.3–1.5 KB flat and 9–10 KB nested on valid input (not broken down here; the `ValidateContext` the API
  requires per call is one part). The `Validate` rows return the context and the `IsValid` rows don't, which is
  likely why they differ by 160–640 B.
- **FluentValidation 12** is 30–90× slower than the baseline and allocates on every call, valid or not.
- **What closed the flat gap.** A first run measured flat `Validate` at 2.18×. Disassembly showed the inlined
  failure-path `ErrorCollector.Add` calls left reference-holding `ValidationError` temporaries in the hot method, so the
  JIT zeroed 96 bytes of stack on every call. `ErrorCollector.Add` is now `[MethodImpl(MethodImplOptions.NoInlining)]`,
  which keeps error construction out of line.

## Regression gate

`benchmarks/Iodine.Validation.Benchmarks.Gate` compares a run with the committed baseline,
`benchmarks/baseline/baseline.json` (ADR 0033). It gates every `Iodine*` benchmark that has a hand-written reference:

- **Time:** the benchmark's median over its hand-written reference's median from the same run. It fails when that ratio
  is more than 10% above the baseline's and the excess is at least 0.5 ns, in every run, with at least two runs.
- **Allocations:** any increase in bytes per operation fails at once.
- **Noise:** a slowdown seen in one run is a *suspect* (exit code 3). CI reruns only the suspects and their references
  and compares both runs; a slowdown that doesn't reproduce passes.

CI runs it in the benchmark job (nightly, manual dispatch with `benchmarks`, or a PR labelled `benchmarks`), writes the
report to the job summary and uploads `baseline-candidate.json`. Locally:

```sh
dotnet run -c Release --project benchmarks/Iodine.Validation.Benchmarks.Gate -- \
  compare --baseline benchmarks/baseline/baseline.json --results BenchmarkDotNet.Artifacts/results
```

To refresh the baseline after an intended change (say why in the PR):

```sh
dotnet run -c Release --project benchmarks/Iodine.Validation.Benchmarks.Gate -- \
  update --results BenchmarkDotNet.Artifacts/results --baseline benchmarks/baseline/baseline.json
```
