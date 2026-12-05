# IODINE0050: Invalid rule set

Severity: Error

## Cause

The first argument of `r.RuleSet(...)` isn't a single member of the validator's generated `Sets` enumeration. Set names are read from syntax because the `Sets` enumeration is generated from them (ADR 0011).

## Example

```csharp
r.RuleSet(Sets.Create | Sets.Update, s => s.RuleFor(x => x.Id).NotEmpty());   // IODINE0050
```

## How to fix

Declare one block per set: `r.RuleSet(Sets.Create, ...)` and `r.RuleSet(Sets.Update, ...)`.
