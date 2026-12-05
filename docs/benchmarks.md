# Benchmarks

Validator-level benchmarks for the targets in [ADR 0019](adr/0019-performance-guarantees.md): every scenario runs a
hand-written `if` chain (the baseline), Iodine.Validation and FluentValidation 12 over the same rules, with
`[MemoryDiagnoser]`.

## Reproduce

Run from the repository root (BenchmarkDotNet locates the project from the working directory):

```sh
dotnet run -c Release --project benchmarks/Iodine.Validation.Benchmarks -- \
  --filter '*FlatValidBenchmarks*' '*FlatInvalidBenchmarks*' '*NestedValidBenchmarks*' '*IsValidBenchmarks*' \
  --exporters github
```

BenchmarkDotNet 0.16.0-preview.2 is used because 0.15.8 doesn't recognise the `net11.0` runtime. Benchmarks run
out of process with the default toolchain and job. Markdown tables land in
`BenchmarkDotNet.Artifacts/results/*-report-github.md`. The per-rule micro-benchmarks in `Rules/` are excluded by the
filter.

## Scenarios

The code lives in `benchmarks/Iodine.Validation.Benchmarks/Scenarios/`.

| Scenario | Model | Rules |
|---|---|---|
| Flat | `CreateUser(Name, Email, Password, Age)` | Name `NotEmpty`, `MaximumLength(50)`; Email `NotEmpty`, `EmailAddress`; Password `NotEmpty`, `MinimumLength(8)`; Age `InclusiveBetween(18, 120)` |
| Nested | `Order(Customer, Email, Total, Shipping: Address, Lines: List<OrderLine>)` with 5 lines | Customer `NotEmpty`; Email `EmailAddress`; Total `InclusiveBetween(0, 10000)`; Shipping `NotNull` + Address validator (City `NotEmpty`, `MaximumLength(50)`; PostCode `Matches(^[0-9]{5}$)`); Lines `MinCount(1)` + each line (Sku `NotEmpty`, `Length(3, 8)`; Quantity `GreaterThan(0)`) |

- All three implementations stop at the first failing rule of a property (Iodine's default, `RuleLevelCascadeMode = Stop`
  in FluentValidation, `else if` in the hand-written code) and share one `[GeneratedRegex]`.
- The hand-written `Validate` returns a lazily created `List` of `(Path, Code)` errors, so it allocates only on failure,
  like Iodine.
- Each class's `[GlobalSetup]` checks that the three implementations agree (0 errors on valid input, 4 on the invalid
  user) and throws if they don't.
- `FlatInvalidBenchmarks` uses `CreateUser("", "nope", "short", 10)`: exactly one rule fails per property, 4 errors.
- `IsValidBenchmarks` compares Iodine's short-circuiting `IsValid` with `Validate(...).IsValid` on valid input.
  FluentValidation has no short-circuiting equivalent, so it is measured with `Validate(...).IsValid`.

## Results

```
BenchmarkDotNet v0.16.0-preview.2, macOS 27.2.1 [Darwin 27.2.0]
Apple M5 Pro, 1 CPU, 18 logical and 18 physical cores
.NET SDK 11.0.100
  [Host] : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a
Default job, out of process, 2026-12-06
```

### Flat, valid (`FlatValidBenchmarks`)

| Method           | Mean       | StdDev     | Ratio | Allocated |
|----------------- |-----------:|-----------:|------:|----------:|
| HandWritten      |   4.392 ns |  0.6249 ns |  1.00 |         - |
| Iodine           |   4.456 ns |  0.2638 ns |  1.03 |         - |
| FluentValidation | 129.865 ns | 10.2877 ns | 30.07 |     696 B |

### Flat, invalid (`FlatInvalidBenchmarks`, 4 errors)

| Method           | Mean        | StdDev    | Ratio | Allocated |
|----------------- |------------:|----------:|------:|----------:|
| HandWritten      |    25.06 ns |  0.867 ns |  1.00 |     216 B |
| Iodine           |    21.00 ns |  0.906 ns |  0.84 |     152 B |
| FluentValidation | 1,739.38 ns | 66.593 ns | 69.50 |    8936 B |

### Nested object + collection, valid (`NestedValidBenchmarks`)

| Method           | Mean        | StdDev    | Ratio | Allocated |
|----------------- |------------:|----------:|------:|----------:|
| HandWritten      |    15.69 ns |  0.598 ns |  1.00 |         - |
| Iodine           |    16.73 ns |  0.367 ns |  1.07 |         - |
| FluentValidation | 1,363.41 ns | 65.278 ns | 87.03 |    5824 B |

### `IsValid` vs `Validate`, valid (`IsValidBenchmarks`)

| Method                           | Categories | Mean         | StdDev     | Ratio | Allocated |
|--------------------------------- |----------- |-------------:|-----------:|------:|----------:|
| HandWritten_Flat                 | Flat       |     3.795 ns |  0.0597 ns |  1.00 |         - |
| Iodine_IsValid_Flat              | Flat       |     3.987 ns |  0.0518 ns |  1.05 |         - |
| Iodine_Validate_Flat             | Flat       |     4.184 ns |  0.0743 ns |  1.10 |         - |
| FluentValidation_Validate_Flat   | Flat       |   133.333 ns |  1.7516 ns | 35.14 |     696 B |
| HandWritten_Nested               | Nested     |    15.401 ns |  0.2672 ns |  1.00 |         - |
| Iodine_IsValid_Nested            | Nested     |    15.982 ns |  0.7589 ns |  1.04 |         - |
| Iodine_Validate_Nested           | Nested     |    16.964 ns |  0.7839 ns |  1.10 |         - |
| FluentValidation_Validate_Nested | Nested     | 1,380.900 ns | 68.8788 ns | 89.69 |    5824 B |

## Conclusions

- **0 B on valid input: met** for `Validate` and `IsValid`, flat and nested with a collection.
- **Within 1.2× of the hand-written baseline: met in every scenario** (1.03–1.10×).
- **Invalid input:** Iodine is faster than the hand-written baseline (0.84×) and allocates less (152 B vs 216 B),
  because errors are structs in one array that reference per-call-site descriptors.
- **What closed the flat gap.** A first run measured flat `Validate` at 2.18×. Disassembly showed the inlined
  failure-path `ErrorCollector.Add` calls left reference-holding `ValidationError` temporaries in the hot method, so the
  JIT zeroed 96 bytes of stack on every call. `ErrorCollector.Add` is now `[MethodImpl(MethodImplOptions.NoInlining)]`,
  which keeps error construction out of line; the measurements above are with that change.
- FluentValidation 12 is 30–90× slower than the baseline and allocates on every call, valid or not.
