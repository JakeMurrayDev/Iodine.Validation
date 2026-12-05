# IODINE0040: Lambda must have an expression body

Severity: Error

## Cause

A lambda given to `Must`, `When` or `Unless` has a block body. Lambdas are inlined into generated code, so they must be single expressions (ADR 0002).

## Example

```csharp
r.RuleFor(x => x.Sku).Must(s => { return s.Length == 8; });   // IODINE0040
```

## How to fix

Use an expression body (`Must(s => s.Length == 8)`), or move the logic into a method and pass it as a method group (`Must(IsSku)`).
