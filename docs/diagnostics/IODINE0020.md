# IODINE0020: Invalid selector

Severity: Error

## Cause

A selector (the lambda given to `RuleFor`, `RuleForEach`, or a cross-property rule argument) isn't a chain of property or field reads on the lambda parameter, or `RuleForEach` selects something that isn't a collection. Method calls, indexers, arithmetic and other expressions aren't supported (ADR 0010, ADR 0016).

## Example

```csharp
r.RuleFor(x => x.Name.Trim()).NotEmpty();          // IODINE0020
r.RuleFor(x => x.End).GreaterThan(x => x.Start + 1);  // IODINE0020
```

## How to fix

Select a member (`x => x.Name`, `x => x.Address.City`) and move the computation into `Must`: `r.RuleFor(x => x.Name).Must(n => n.Trim().Length > 0);`. Intermediate nulls are handled for you: a null `Address` skips the chain.
