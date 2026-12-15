# Iodine.Validation

[![CI](https://github.com/JakeMurrayDev/Iodine.Validation/actions/workflows/ci.yml/badge.svg?branch=master)](https://github.com/JakeMurrayDev/Iodine.Validation/actions/workflows/ci.yml?query=branch%3Amaster)
[![NuGet](https://img.shields.io/nuget/vpre/Iodine.Validation?logo=nuget&label=nuget)](https://www.nuget.org/packages/Iodine.Validation)
[![NuGet downloads](https://img.shields.io/nuget/dt/Iodine.Validation?logo=nuget&label=downloads)](https://www.nuget.org/packages/Iodine.Validation)
[![Docs](https://github.com/JakeMurrayDev/Iodine.Validation/actions/workflows/pages.yml/badge.svg?branch=master)](https://jakemurraydev.github.io/Iodine.Validation/)
[![.NET 10 | 11](https://img.shields.io/badge/.NET-10%20%7C%2011-512BD4?logo=dotnet)](https://dotnet.microsoft.com/download)
[![License: MIT](https://img.shields.io/badge/license-MIT-green)](https://github.com/JakeMurrayDev/Iodine.Validation/blob/master/LICENSE)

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

**Documentation:** <https://jakemurraydev.github.io/Iodine.Validation/> (guides, a live playground, every diagnostic and decision record).

> **Release candidate.** This README covers `1.0.0-rc.3`. The API may still change before `1.0.0`; please
> report bugs in the [issue tracker](https://github.com/JakeMurrayDev/Iodine.Validation/issues).

## Install

While only release candidates are on NuGet, add `--prerelease` (without it, `dotnet add package` looks for a stable
version and finds none):

```bash
dotnet add package Iodine.Validation --prerelease
```

The source generator and analyzers ship inside `Iodine.Validation`, so there is nothing else to add. The libraries target
.NET 10 and .NET 11. The integration packages are optional:

| Package | Version | Use it for |
|---|---|---|
| [Iodine.Validation](https://www.nuget.org/packages/Iodine.Validation) | [![Iodine.Validation](https://img.shields.io/nuget/vpre/Iodine.Validation?logo=nuget&label=)](https://www.nuget.org/packages/Iodine.Validation) | Validators, rules and results, with the generator and analyzers. No package dependencies. |
| [Iodine.Validation.AspNetCore](https://www.nuget.org/packages/Iodine.Validation.AspNetCore) | [![Iodine.Validation.AspNetCore](https://img.shields.io/nuget/vpre/Iodine.Validation.AspNetCore?logo=nuget&label=)](https://www.nuget.org/packages/Iodine.Validation.AspNetCore) | Minimal API validation and problem details |
| [Iodine.Validation.Blazor](https://www.nuget.org/packages/Iodine.Validation.Blazor) | [![Iodine.Validation.Blazor](https://img.shields.io/nuget/vpre/Iodine.Validation.Blazor?logo=nuget&label=)](https://www.nuget.org/packages/Iodine.Validation.Blazor) | The `<Validator>` form component |
| [Iodine.Validation.Grpc](https://www.nuget.org/packages/Iodine.Validation.Grpc) | [![Iodine.Validation.Grpc](https://img.shields.io/nuget/vpre/Iodine.Validation.Grpc?logo=nuget&label=)](https://www.nuget.org/packages/Iodine.Validation.Grpc) | gRPC status details and a server interceptor |
| [Iodine.Validation.Testing](https://www.nuget.org/packages/Iodine.Validation.Testing) | [![Iodine.Validation.Testing](https://img.shields.io/nuget/vpre/Iodine.Validation.Testing?logo=nuget&label=)](https://www.nuget.org/packages/Iodine.Validation.Testing) | Assertions for any test framework |

## Changes in RC.3

- Use an instance `Rules` method to call constructor-injected services from `Must` and `MustAsync`. Static rules continue to work. See [dependency injection](https://jakemurraydev.github.io/Iodine.Validation/guides/dependency-injection).
- **Blazor on .NET 10** now blocks synchronous submission while validation is pending. For async rules, use `OnSubmit` and await `ValidateEditContextAsync()` as shown in the [Blazor guide](https://jakemurraydev.github.io/Iodine.Validation/guides/blazor). On .NET 11, keep using `OnValidSubmit`.
- Older field checks can no longer clear newer errors, and unrelated null parameters no longer hide an incorrectly applied Minimal API filter.

## Reading results

Each validator gets a generated `Paths` class with a constant for every path it can report, under its path naming.
Look issues up by path without allocating, and format a message once:

```csharp
ValidationResult result = CreateUserValidator.Instance.Validate(user);

if (result.TryGetFirst(CreateUserValidator.Paths.Email, out ValidationError error))
{
    emailMessage = error.FormatMessage();   // cached on the rule; later calls allocate nothing
}

bool ageHasIssues = result.HasErrors(CreateUserValidator.Paths.Age);
foreach (ref readonly ValidationError issue in result.ErrorsFor(OrderValidator.Paths.LinesAt(0, LineValidator.Paths.Sku)))
{
    // every issue at "Lines[0].Sku", of any severity
}
```

`WithPath` reports a wrapped value at the path a form expects, and names the constant after it:

```csharp
r.RuleFor(x => x.Email.Value).NotEmpty().EmailAddress().WithPath("Email");   // path "Email", not "Email.Value"
```

Results, errors and the other public structs implement `IEquatable<T>`; a result compares by the identity of its issues.
See ADRs [0036](docs/adr/0036-equality-on-public-structs.md), [0037](docs/adr/0037-cached-messages-and-span-formatting.md),
[0038](docs/adr/0038-allocation-free-path-lookups.md) and [0039](docs/adr/0039-generated-paths-and-withpath.md).

## Performance

Mean time and bytes allocated per call, the same rules in every column
([scenarios and full tables](docs/benchmarks.md)):

| Scenario | Hand-written `if`s | **Iodine.Validation** | ZeroAlloc.Validation 3.0 | FluentValidation 12.1 | DataAnnotations (M.E.Validation 11.0) |
|---|---:|---:|---:|---:|---:|
| Flat, valid | 3.85 ns, 0 B | **3.86 ns, 0 B** | 3.90 ns, 0 B | 118.3 ns, 696 B | 254.8 ns, 1,328 B |
| Flat, invalid (4 errors) | 22.74 ns, 216 B | **19.60 ns, 152 B** | 18.96 ns, 152 B | 1,572.7 ns, 8,936 B | 626.7 ns, 2,912 B |
| Nested + 5-item collection, valid | 15.13 ns, 0 B | **15.40 ns, 0 B** | 23.77 ns, 0 B | 1,259.2 ns, 5,824 B | 1,659.8 ns, 9,688 B |
| Flat, `IsValid` | 3.47 ns, 0 B | **3.64 ns, 0 B** | 4.29 ns, 0 B ¹ | 127.7 ns, 696 B ¹ | 251.3 ns, 1,328 B ¹ |
| Nested, `IsValid` | 14.28 ns, 0 B | **14.63 ns, 0 B** | 25.87 ns, 0 B ¹ | 1,251.5 ns, 5,824 B ¹ | 1,698.9 ns, 9,688 B ¹ |
| Flat + 1 async rule, `IsValidAsync`, completing synchronously | 7.10 ns, 0 B | **15.41 ns, 0 B** | – | 211.7 ns, 768 B ¹ | – |

¹ No short-circuiting `IsValid`; measured as `Validate` plus an error check.

Apple M5 Pro (Arm64), macOS 27.2, .NET 11.0.0, BenchmarkDotNet 0.16.0-preview.2, default job, idle machine, 2026-12-08.
Reproduce from the repository root:

```bash
dotnet run -c Release --project benchmarks/Iodine.Validation.Benchmarks -- \
  --filter '*FlatValidBenchmarks*' '*FlatInvalidBenchmarks*' '*NestedValidBenchmarks*' '*IsValidBenchmarks*' '*AsyncBenchmarks*' \
  --exporters json github
```

Zero allocation on the valid path is asserted by unit tests; CI fails a change that makes an Iodine benchmark more than
10% slower relative to the hand-written code, or makes it allocate more
([ADR 0033](docs/adr/0033-benchmark-comparisons-and-regression-gate.md)).

## Docs

- **[Documentation site](https://jakemurraydev.github.io/Iodine.Validation/)**: guides, a live playground, every diagnostic and decision record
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
