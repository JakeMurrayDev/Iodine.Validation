# IODINE0043: Condition must precede the rules of the chain

Severity: Error

## Cause

A chain-level `When` or `Unless` comes after a rule. Conditions apply to the whole chain and must come first, so reading order equals execution order (ADR 0010). The condition is ignored.

## Example

```csharp
r.RuleFor(x => x.Vat).NotEmpty().When(x => x.IsCompany);   // IODINE0043
```

## How to fix

Move the condition before the rules: `r.RuleFor(x => x.Vat).When(x => x.IsCompany).NotEmpty();`.
