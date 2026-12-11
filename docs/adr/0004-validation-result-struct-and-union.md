# 0004. ValidationResult: zero-allocation struct, non-boxing union on .NET 11

- Status: Accepted (amended by ADR 0007 for error shape, ADR 0009 for severity, ADR 0036 for equality)
- Date: 2026-12-05

## Context

FluentValidation allocates a `List<ValidationFailure>` per call, with formatted strings and a boxed `AttemptedValue` per failure. C# 15 (.NET 11) introduces union types. Compiler-generated `union` declarations expose `object? Value` and box value-type cases, but **hand-written unions** (`[System.Runtime.CompilerServices.Union]`) may add `HasValue` and `TryGetValue(out T)` members, which the compiler uses for null and type patterns instead of `Value` — avoiding boxing. Exhaustiveness is based on the case types defined by the single-parameter public constructors. `UnionAttribute`/`IUnion` ship in the .NET 11 runtime.

## Decision

A single, multi-targeted package. `ValidationResult` is a `readonly struct` on all targets; on `net11.0` it is additionally a hand-written union:

```csharp
#if NET11_0_OR_GREATER
[Union]
#endif
public readonly struct ValidationResult
#if NET11_0_OR_GREATER
    : IUnion
#endif
{
    private readonly Issues? _issues;                 // null ⇒ no issues ⇒ zero allocation
    public ValidationResult(Valid v);
    public ValidationResult(Invalid i);
    public bool IsValid { get; }
    public ReadOnlySpan<ValidationError> Errors { get; }
    public object? Value { get; }                     // never allocates: cached boxed Valid or the Invalid instance
    public bool HasValue => true;
    public bool TryGetValue(out Valid v);
    public bool TryGetValue(out Invalid i);
}
```

- `default(ValidationResult)` is valid (union soundness holds).
- On .NET 11: `result switch { Valid => …, Invalid i => … }` is exhaustive and non-boxing.

## Alternatives considered

- **Separate `Iodine.Validation.Unions` package** with a wrapper union — rejected: a separate assembly can't make the core type a union, so consumers would convert between types.
- **Always-allocated result class** (FluentValidation) — rejected: allocates on every call.
- **Compiler `union` keyword for the result** — rejected: requires C# 15 for all consumers and boxes via `Value`.

## Consequences

- Conditional compilation in the core for the union surface.
- Consumers on older TFMs see a plain struct with `IsValid`/`Errors`.
