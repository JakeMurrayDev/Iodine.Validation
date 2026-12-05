# 0017. `[Rule]` static methods; the built-in catalog uses the same mechanism

- Status: Accepted
- Date: 2026-12-05

## Decision

```csharp
public static class SkuRules
{
    [Rule(Code = "Sku", Message = "{DisplayName} must be a valid SKU.")]
    public static bool IsSku(string value) => value.Length == 8 && char.IsLetter(value[0]);

    [Rule(Message = "{DisplayName} must be a multiple of {Factor}.")]
    public static bool MultipleOf(int value, int factor) => value % factor == 0;
}

r.RuleFor(x => x.Sku).IsSku();
r.RuleFor(x => x.Qty).MultipleOf(4);
```

- First parameter is the validated value (`in T` for large structs; `ReadOnlySpan<char>` accepted for strings). Additional parameters are rule arguments (ADR 0016) named in templates.
- The generator emits typed builder stubs and, at the use site, a **direct static call** — JIT-inlinable.
- Works **across assemblies** — `[Rule]` read from referenced metadata, enabling shared rule packages.
- Async variant: `[Rule]` methods returning `ValueTask<bool>` with a `CancellationToken` (ADR 0018).
- **The built-in catalog is written with `[Rule]`** — dogfooded, not special-cased.

## v1 built-in catalog

- Presence: `NotNull`, `Null`, `NotEmpty`, `Empty`
- Comparison (generic math, no boxing; constant or selector): `Equal`, `NotEqual`, `LessThan`, `LessThanOrEqual`, `GreaterThan`, `GreaterThanOrEqual`, `InclusiveBetween`, `ExclusiveBetween`
- Strings: `Length`, `MinimumLength`, `MaximumLength`, `Matches` (`[GeneratedRegex]` only), `EmailAddress`, `Url`, `StartsWith`, `EndsWith`, `Contains`
- Enums: `IsInEnum` (emitted as switch/range check)
- Numbers: `PrecisionScale`
- Collections: `Count`, `MinCount`, `MaxCount`, `Unique`, `Unique(selector)`
- Sets: `In(...)`, `NotIn(...)` (switch or frozen set)

## Alternatives considered

- `.Satisfies(SkuRules.IsSku)` only — simpler, reads worse, and built-ins would differ from user rules.
