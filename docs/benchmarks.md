# Benchmarks

Validator-level benchmarks for the targets in [ADR 0019](adr/0019-performance-guarantees.md): every scenario runs a
hand-written `if` chain (the baseline), Iodine.Validation and FluentValidation 12 over the same rules, with
`[MemoryDiagnoser]`.

## Reproduce

```sh
dotnet run -c Release --project benchmarks/Iodine.Validation.Benchmarks -- \
  --filter '*FlatValidBenchmarks*' '*FlatInvalidBenchmarks*' '*NestedValidBenchmarks*' '*IsValidBenchmarks*' \
  --inProcess --exporters github
```

`--inProcess` is required for now: BenchmarkDotNet 0.15.8 does not recognise the `net11.0` runtime and its default
out-of-process toolchain fails with `GetRuntimeVersion not implemented for NotRecognized`. The in-process emit toolchain
measures the same JIT-compiled code, but without per-benchmark process isolation. Markdown tables land in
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
BenchmarkDotNet v0.15.8, macOS 27.2.1 (26B131) [Darwin 27.2.0]
Apple M5 Pro, 1 CPU, 18 logical and 18 physical cores
.NET SDK 11.0.100
  [Host] : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a
Toolchain=InProcessEmitToolchain, default job (no --job override), 2026-12-06
```

### Flat, valid (`FlatValidBenchmarks`)

| Method           | Mean       | Error     | StdDev     | Ratio | Allocated |
|----------------- |-----------:|----------:|-----------:|------:|----------:|
| HandWritten      |   2.852 ns | 0.0256 ns |  0.0227 ns |  1.00 |         - |
| Iodine           |   6.213 ns | 0.1472 ns |  0.2801 ns |  2.18 |         - |
| FluentValidation | 136.820 ns | 4.2351 ns | 12.4874 ns | 47.97 |     696 B |

### Flat, invalid (`FlatInvalidBenchmarks`, 4 errors)

| Method           | Mean        | Error     | StdDev    | Ratio | Allocated | Alloc Ratio |
|----------------- |------------:|----------:|----------:|------:|----------:|------------:|
| HandWritten      |    25.54 ns |  0.730 ns |  2.153 ns |  1.01 |     216 B |        1.00 |
| Iodine           |    18.46 ns |  0.688 ns |  2.029 ns |  0.73 |     152 B |        0.70 |
| FluentValidation | 1,603.31 ns | 24.029 ns | 21.301 ns | 63.22 |    8936 B |       41.37 |

### Nested object + collection, valid (`NestedValidBenchmarks`)

| Method           | Mean        | Error     | StdDev     | Ratio  | Allocated |
|----------------- |------------:|----------:|-----------:|-------:|----------:|
| HandWritten      |    17.33 ns |  0.457 ns |   1.347 ns |   1.01 |         - |
| Iodine           |    18.36 ns |  0.589 ns |   1.736 ns |   1.07 |         - |
| FluentValidation | 1,929.41 ns | 47.918 ns | 141.287 ns | 112.01 |    5992 B |

### `IsValid` vs `Validate`, valid (`IsValidBenchmarks`)

| Method                           | Categories | Mean         | Error      | StdDev      | Ratio  | Allocated |
|--------------------------------- |----------- |-------------:|-----------:|------------:|-------:|----------:|
| HandWritten_Flat                 | Flat       |     3.402 ns |  0.0878 ns |   0.2373 ns |   1.00 |         - |
| Iodine_IsValid_Flat              | Flat       |     4.872 ns |  0.1203 ns |   0.2972 ns |   1.44 |         - |
| Iodine_Validate_Flat             | Flat       |     5.777 ns |  0.1985 ns |   0.5853 ns |   1.71 |         - |
| FluentValidation_Validate_Flat   | Flat       |   124.264 ns |  0.8606 ns |   0.8050 ns |  36.69 |     696 B |
| HandWritten_Nested               | Nested     |    14.741 ns |  0.2975 ns |   0.3055 ns |   1.00 |         - |
| Iodine_IsValid_Nested            | Nested     |    18.111 ns |  0.3795 ns |   0.6647 ns |   1.23 |         - |
| Iodine_Validate_Nested           | Nested     |    16.826 ns |  0.2173 ns |   0.1927 ns |   1.14 |         - |
| FluentValidation_Validate_Nested | Nested     | 1,960.056 ns | 39.2215 ns | 106.7050 ns | 133.02 |    5992 B |

BenchmarkDotNet flagged several of the single-digit-nanosecond results as multimodal, so treat differences under about
1 ns as noise.

## Conclusions

- **0 B on valid input: met.** Iodine allocates nothing for `Validate` or `IsValid` on valid input, flat or nested
  with a collection. FluentValidation allocates 696 B (flat) and 5,992 B (nested) per call on valid input.
- **Within 1.2× of the hand-written baseline: met for nested, not met for flat.**
  - Nested `Validate`: 1.07× (and 1.14× in the `IsValid` class run). Nested `IsValid`: 1.23×, just over.
  - Flat `Validate`: **2.18×** (6.2 ns vs 2.9 ns, about +3.4 ns) and 1.71× in the second run. Flat `IsValid`: **1.44×**
    (+1.5 ns).
  - Flat invalid: Iodine is faster than the hand-written baseline (0.73×) and allocates less (152 B vs 216 B), because
    it stores errors as structs in one array.
- **Why flat `Validate` misses the target.** The generated code is a plain `if` chain over the same rule methods
  (`obj/.../generated/.../CreateUserValidator.g.cs`), and at Tier 1 the JIT inlines `Validate` → `ValidateInto` →
  `ValidateCore` into the caller. The cost is fixed per call, not per rule. Disassembly (`DOTNET_JitDisasm`) of the Tier-1
  `FlatValidBenchmarks.Iodine` shows a 160-byte stack frame, 96 bytes of which are zeroed in the prolog on every call.
  The hand-written method uses a 48-byte frame and zeroes 8 bytes. The zeroed slots are the `ErrorCollector` and the
  `ValidationError` temporaries from the inlined failure-path `__collector.Add(path, rule)` calls. These temporaries
  hold object references, so the JIT must zero-initialise them even when no rule fails. Add the `ThrowIfNull`, the
  `(sets & Sets.Default)` test, the path-prefix check and `ToResult`, and you get roughly 3 ns. On a 3 ns validator
  that doubles the time. On the 17 ns nested validator it disappears into the noise. Fix to try (not applied here,
  since it touches `src/`): keep the error-construction path out of line, for example by making
  `ErrorCollector.Add(string, RuleDescriptor)` `[MethodImpl(MethodImplOptions.NoInlining)]`. The hot method then
  carries no reference-holding struct temporaries.
- Flat `IsValid` has no collector, and its generated body is the same `if` chain as the baseline. The remaining
  +1.5 ns covers the `ArgumentNullException.ThrowIfNull` and the `Instance` load. It was not disassembled, so this
  is unconfirmed.
- FluentValidation is 37–133× slower than the baseline and allocates on every call, valid or not.
