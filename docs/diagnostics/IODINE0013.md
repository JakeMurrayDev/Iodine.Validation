# IODINE0013: Rule chain has no rules

Severity: Warning

## Cause

A `RuleFor` or `RuleForEach` chain has no rules (only modifiers, or nothing), so it validates nothing.

## Example

```csharp
r.RuleFor(x => x.Sku);   // IODINE0013
```

## How to fix

Add rules to the chain, or remove it.
