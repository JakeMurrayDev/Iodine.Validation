# 0007. Struct errors referencing per-rule descriptors; lazy, localizable messages

- Status: Accepted (amends the error shape sketched in ADR 0004; amended by ADR 0036 for equality, ADR 0037 for message caching)
- Date: 2026-12-05

## Context

Formatting a message string per failure costs allocations and forces localization at validation time. Zod, Rust `validator`, and Validot represent issues as code + path + arguments and format late. Microsoft.Extensions.Validation (.NET 11) localizes via `IStringLocalizer` with keys `{Type}_{Member}_{Attr}_Error` → `{Type}_{Attr}_Error` → `{Attr}_Error`.

## Decision

```csharp
public readonly struct ValidationError
{
    public string Path { get; }
    public RuleDescriptor Rule { get; }
    public Severity Severity { get; }
    public object? AttemptedValue { get; }   // opt-in, ADR 0020
    public string Code => Rule.Code;
    public string FormatMessage(IValidationMessageFormatter? formatter = null, CultureInfo? culture = null);
}

public sealed class RuleDescriptor   // static readonly, one per rule call site, created at type init
{
    public string Code { get; }
    public string DisplayName { get; }
    public string LocalizationKey { get; }
    public string DefaultTemplate { get; }
    public ReadOnlySpan<RuleArg> Args { get; }
}
```

- Failure allocates only `Invalid` + the `ValidationError[]` (+ path strings for nested/indexed paths).
- **No message formatting during validation.** `FormatMessage` runs when a consumer reads it.
- Rule arguments are compile-time constants (or static members read once) stored per call site.
- Localization keys follow the M.E.V convention: `{Type}_{Member}_{Rule}_Error` → `{Type}_{Rule}_Error` → `{Rule}_Error`. An `IStringLocalizer`-backed formatter is provided; default templates are English.
- `.WithMessage()`, `.WithCode()`, `.WithSeverity()`, `.WithName()` are baked into the descriptor at compile time. `[Display(Name=...)]` supplies `DisplayName` when present.

## Alternatives considered

- Eager formatting into `Message` strings — simpler, but a string per error and localization locked at validation time.

## Consequences

- Consumers must call `FormatMessage` (or the shaping helpers in ADR 0020) to obtain text.
- Message placeholders: `{DisplayName}`, `{PropertyName}`, `{PropertyValue}` (only with attempted values), `{ComparisonName}`, plus named rule arguments.
