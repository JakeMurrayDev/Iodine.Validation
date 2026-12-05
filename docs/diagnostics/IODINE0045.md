# IODINE0045: Modifier doesn't follow a rule

Severity: Error

## Cause

`WithMessage`, `WithCode` or `WithSeverity` modifies the rule just before it, but there's no rule before it, or the previous call is `SetValidator` (child validators report their own errors). The modifier is ignored.

## Example

```csharp
r.RuleFor(x => x.Sku).WithMessage("Required.").NotEmpty();   // IODINE0045
```

## How to fix

Put the modifier right after the rule it modifies: `r.RuleFor(x => x.Sku).NotEmpty().WithMessage("Required.");`.
