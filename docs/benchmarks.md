# Benchmarks

Validator-level benchmarks for the targets in [ADR 0019](adr/0019-performance-guarantees.md) and
[ADR 0033](adr/0033-benchmark-comparisons-and-regression-gate.md): every scenario runs the same rules through a
hand-written `if` chain (the baseline), Iodine.Validation, FluentValidation 12, ZeroAlloc.Validation 3 and
DataAnnotations via Microsoft.Extensions.Validation 11, with `[MemoryDiagnoser]`.

## Reproduce

Run from the repository root (BenchmarkDotNet locates the project from the working directory):

```sh
dotnet run -c Release --project benchmarks/Iodine.Validation.Benchmarks -- \
  --filter '*FlatValidBenchmarks*' '*FlatInvalidBenchmarks*' '*NestedValidBenchmarks*' '*IsValidBenchmarks*' '*AsyncBenchmarks*' \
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
- `AsyncBenchmarks` is the async-completing-synchronously scenario from ADR 0019, added with async validation (ADR 0018).

## Results

Measured on an idle machine. `Ratio` is the mean over the hand-written row's mean. Absolute numbers depend on the
machine; the ratios are what carry over to other hardware.

```
BenchmarkDotNet v0.16.0-preview.2, macOS 27.2.1 (26B131) [Darwin 27.2.0]
Apple M5 Pro, 1 CPU, 18 logical and 18 physical cores
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a
  DefaultJob : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a
Default job, out of process, 2026-12-08
```

### Flat, valid (`FlatValidBenchmarks`)

| Method | Mean | StdDev | Ratio | Allocated |
|---|---:|---:|---:|---:|
| HandWritten | 3.847 ns | 0.0020 ns | 1.00 | - |
| Iodine | 3.855 ns | 0.0029 ns | 1.00 | - |
| FluentValidation | 118.328 ns | 0.2980 ns | 30.76 | 696 B |
| ZeroAllocValidation | 3.895 ns | 0.0032 ns | 1.01 | - |
| DataAnnotations | 254.812 ns | 0.5706 ns | 66.24 | 1,328 B |

### Flat, invalid (`FlatInvalidBenchmarks`, 4 errors)

| Method | Mean | StdDev | Ratio | Allocated |
|---|---:|---:|---:|---:|
| HandWritten | 22.74 ns | 0.074 ns | 1.00 | 216 B |
| Iodine | 19.60 ns | 0.121 ns | 0.86 | 152 B |
| FluentValidation | 1,572.70 ns | 5.115 ns | 69.16 | 8,936 B |
| ZeroAllocValidation | 18.96 ns | 0.041 ns | 0.83 | 152 B |
| DataAnnotations | 626.73 ns | 3.605 ns | 27.56 | 2,912 B |

### Nested object + collection, valid (`NestedValidBenchmarks`)

| Method | Mean | StdDev | Ratio | Allocated |
|---|---:|---:|---:|---:|
| HandWritten | 15.13 ns | 0.320 ns | 1.00 | - |
| Iodine | 15.40 ns | 0.028 ns | 1.02 | - |
| FluentValidation | 1,259.16 ns | 8.757 ns | 83.28 | 5,824 B |
| ZeroAllocValidation | 23.77 ns | 0.299 ns | 1.57 | - |
| DataAnnotations | 1,659.80 ns | 5.765 ns | 109.78 | 9,688 B |

### `IsValid` vs `Validate`, valid (`IsValidBenchmarks`)

The first group is the flat model, the second the nested one.

| Method | Mean | StdDev | Ratio | Allocated |
|---|---:|---:|---:|---:|
| HandWritten_Flat | 3.470 ns | 0.0023 ns | 1.00 | - |
| Iodine_IsValid_Flat | 3.640 ns | 0.0179 ns | 1.05 | - |
| Iodine_Validate_Flat | 4.037 ns | 0.0026 ns | 1.16 | - |
| FluentValidation_Validate_Flat | 127.737 ns | 3.2698 ns | 36.81 | 696 B |
| ZeroAllocValidation_Validate_Flat | 4.294 ns | 0.0459 ns | 1.24 | - |
| DataAnnotations_Validate_Flat | 251.320 ns | 2.0697 ns | 72.42 | 1,328 B |
| HandWritten_Nested | 14.284 ns | 0.0541 ns | 1.00 | - |
| Iodine_IsValid_Nested | 14.634 ns | 0.1107 ns | 1.02 | - |
| Iodine_Validate_Nested | 15.488 ns | 0.0552 ns | 1.08 | - |
| FluentValidation_Validate_Nested | 1,251.514 ns | 5.4075 ns | 87.62 | 5,824 B |
| ZeroAllocValidation_Validate_Nested | 25.870 ns | 0.5723 ns | 1.81 | - |
| DataAnnotations_Validate_Nested | 1,698.937 ns | 12.5942 ns | 118.94 | 9,688 B |

### Async, completing synchronously (`AsyncBenchmarks`)

The flat model plus one async rule on Email whose check returns a completed `ValueTask<bool>`. The hand-written row
runs the same `if` chain and awaits the same check in one `async` method.

| Method | Mean | StdDev | Ratio | Allocated |
|---|---:|---:|---:|---:|
| HandWritten_CompletingSynchronously | 7.100 ns | 0.0086 ns | 1.00 | - |
| Iodine_IsValidAsync_CompletingSynchronously | 15.413 ns | 0.0429 ns | 2.17 | - |
| Iodine_ValidateAsync_CompletingSynchronously | 19.244 ns | 0.0602 ns | 2.71 | - |
| FluentValidation_ValidateAsync | 211.722 ns | 0.2869 ns | 29.82 | 768 B |

## Conclusions

- **0 B on valid input: met** for `Validate`, `IsValid`, `ValidateAsync` and `IsValidAsync`, flat and nested with a
  collection.
- **Within 1.2× of the hand-written baseline: met in every synchronous scenario** (0.86–1.16×).
- **Async completing synchronously: not met.** `IsValidAsync` is 2.2× and `ValidateAsync` 2.7× the hand-written
  `async` method, about 8–12 ns more, with no allocation. The generated validator still runs one `async` method that
  carries the `ErrorCollector` through its state machine, where the hand-written code carries a `bool`. Generated
  validators used to run two nested state machines (5.1× and 5.6×); `ValidateIntoAsync` now returns the core task
  directly when there's no path prefix. Closing the rest needs a dedicated short-circuiting `IsValidAsync` path.
- **Invalid input:** Iodine is faster than the hand-written baseline (0.86×) and allocates less (152 B vs 216 B),
  because errors are structs in one array that reference per-call-site descriptors.
- **ZeroAlloc.Validation** matches Iodine on the flat model (both at the hand-written baseline, both 0 B valid and
  152 B invalid) and is about 1.6–1.8× the baseline on the nested model, against Iodine's 1.0–1.1×; it has no
  short-circuiting `IsValid`.
- **DataAnnotations** (Microsoft.Extensions.Validation) is 66–120× slower than the baseline and allocates on every
  call: 1.3 KB flat and 9.7 KB nested on valid input (not broken down here; the `ValidateContext` the API requires
  per call is one part).
- **FluentValidation 12** is 30–90× slower than the baseline and allocates on every call, valid or not.
- **What closed the flat gap.** A first run measured flat `Validate` at 2.18×. Disassembly showed the inlined
  failure-path `ErrorCollector.Add` calls left reference-holding `ValidationError` temporaries in the hot method, so the
  JIT zeroed 96 bytes of stack on every call. `ErrorCollector.Add` is now `[MethodImpl(MethodImplOptions.NoInlining)]`,
  which keeps error construction out of line.

## Regression gate

`benchmarks/Iodine.Validation.Benchmarks.Gate` compares a run with the committed baseline,
`benchmarks/baseline/baseline.json` (ADR 0033, 0041). It gates every `Iodine*` benchmark that has a hand-written reference:

- **Time:** the benchmark's median over its hand-written reference's median from the same run. It fails when that ratio
  is more than 10% above the baseline's and the excess is at least 0.5 ns, in every run, with at least two runs.
- **Allocations:** any increase in bytes per operation fails at once.
- **Noise:** a slowdown seen in one run is a *suspect* (exit code 3). Rerun only the suspects and their references
  (the gate writes their filters with `--suspects <file>`) and compare both runs; a slowdown that doesn't reproduce passes.
- **Missing benchmarks:** a benchmark in the baseline but absent from the run fails, so a rename can't silently ungate
  it. New benchmarks are reported, and gated once they are added to the baseline.

The time ratio depends on the CPU: on the same commit, hosted runners have measured `IsValid_Flat` at 1.01 on one CPU
and 1.26 on another. CI therefore runs the gate with `--timing report-only`. Slowdowns are listed as **Slower** and don't
fail, while new allocations and missing benchmarks still do (ADR 0041). Timing is gated on the machine the baseline
was recorded on.

CI runs the gate in the benchmark job (nightly, manual dispatch with `benchmarks`, or a PR labelled `benchmarks`), writes the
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
