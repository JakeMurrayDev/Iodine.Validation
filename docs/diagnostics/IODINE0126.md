# IODINE0126: RuleSet inside a Case block of a rule chain

Severity: Error

## Cause

A `Case` block of a rule chain (`r.RuleFor(...).Case<T>(...)`) contains a `RuleSet` block. A rule chain belongs to one rule set, so its cases can't declare rule sets of their own (ADR 0028). The `RuleSet` block is dropped.

## Example

```csharp
r.RuleFor(x => x.Payment).Case<Card>(c => c.RuleSet(Sets.Strict, c => c.RuleFor(x => x.Cvv).NotEqual(0)));   // IODINE0126
```

## How to fix

Put the whole rule chain inside the `RuleSet` block, or use a top-level `r.Case<T>(...)`, which may contain `RuleSet` blocks.

```csharp
r.RuleSet(Sets.Strict, r => r.RuleFor(x => x.Payment).Case<Card>(c => c.RuleFor(x => x.Cvv).NotEqual(0)));
```
