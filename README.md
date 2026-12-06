# Iodine.Validation

Source-generated, NativeAOT-compatible, allocation-free-on-success validation for .NET, with a fluent authoring style.

```csharp
[Validator]
public sealed partial class CreateUserValidator : Validator<CreateUser>
{
    static void Rules(RuleSet<CreateUser> r)
    {
        r.RuleFor(x => x.Email).NotEmpty().EmailAddress();
        r.RuleFor(x => x.Age).InclusiveBetween(18, 120);
    }
}
```

`Rules` is a compile-time specification: the generator reads it and emits the code you would have written by hand. It never runs.

> Status: **pre-alpha scaffold**. The design is documented; implementation is in progress.

## Performance

Mean time and bytes allocated per call, the same rules in every column
([scenarios and full tables](docs/benchmarks.md)):

| Scenario | Hand-written `if`s | **Iodine.Validation** | ZeroAlloc.Validation 3.0 | FluentValidation 12.1 | DataAnnotations (M.E.Validation 11.0) |
|---|---:|---:|---:|---:|---:|
| Flat, valid | 3.97 ns, 0 B | **3.88 ns, 0 B** | 3.95 ns, 0 B | 116.6 ns, 696 B | 280.7 ns, 1,488 B |
| Flat, invalid (4 errors) | 23.48 ns, 216 B | **19.64 ns, 152 B** | 19.23 ns, 152 B | 1,607.3 ns, 8,936 B | 622.1 ns, 3,032 B |
| Nested + 5-item collection, valid | 15.03 ns, 0 B | **16.36 ns, 0 B** | 25.77 ns, 0 B | 1,266.9 ns, 5,824 B | 1,713.2 ns, 9,688 B |
| Flat, `IsValid` | 3.55 ns, 0 B | **3.73 ns, 0 B** | 4.10 ns, 0 B ¹ | 125.0 ns, 696 B ¹ | 252.4 ns, 1,328 B ¹ |
| Nested, `IsValid` | 14.35 ns, 0 B | **14.79 ns, 0 B** | 24.85 ns, 0 B ¹ | 1,281.2 ns, 5,824 B ¹ | 1,626.1 ns, 9,048 B ¹ |

¹ No short-circuiting `IsValid`; measured as `Validate` plus an error check.

Apple M5 Pro (Arm64), macOS 27.2, .NET 11.0.0, BenchmarkDotNet 0.16.0-preview.2, default job, 2026-12-06.
**Provisional:** measured while other builds were running on the machine; ratios are stable, absolute times may be
slightly lower on an idle machine. Reproduce from the repository root:

```bash
dotnet run -c Release --project benchmarks/Iodine.Validation.Benchmarks -- \
  --filter '*FlatValidBenchmarks*' '*FlatInvalidBenchmarks*' '*NestedValidBenchmarks*' '*IsValidBenchmarks*' \
  --exporters json github
```

Zero allocation on the valid path is asserted by unit tests; CI fails a change that makes an Iodine benchmark more than
10% slower relative to the hand-written code, or makes it allocate more
([ADR 0033](docs/adr/0033-benchmark-comparisons-and-regression-gate.md)).

## Docs

- [Context & glossary](docs/CONTEXT.md)
- [Architecture decisions](docs/adr/README.md)
- [Deferred / out of scope](docs/DEFERRED.md)

## Build

```bash
dotnet build
dotnet test
```

Requires the .NET 11 SDK (targets `net10.0` and `net11.0`).

## License

MIT
