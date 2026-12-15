# IODINE0031: Unsupported rule argument

Severity: Error

## Cause

A rule argument isn't a constant, a static field or property, a static parameterless method (such as a `[GeneratedRegex]` method), or a selector lambda; or a `params` argument isn't a constant; or the argument is named or passed by reference. Rule arguments are read once at compile time (ADR 0016).

## Example

```csharp
r.RuleFor(x => x.Sku).MaximumLength(DateTime.Now.Second);   // IODINE0031
```

## How to fix

Pass a constant (`MaximumLength(8)`), a static member (`Matches(SkuRegex())`), or a selector (`GreaterThan(x => x.Start)`). Key selectors such as `Unique(x => x.Id)` must be capture-free. Put service-dependent logic in `Must` or `MustAsync`.
