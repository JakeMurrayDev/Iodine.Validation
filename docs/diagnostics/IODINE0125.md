# IODINE0125: Case blocks are not consecutive

Severity: Error

## Cause

Consecutive `Case` blocks form one switch in which at most one case runs (ADR 0028). A `Case` block separated from earlier ones by another rule or statement would start a second switch, so the "at most one" guarantee would silently not hold across them.

## Example

```csharp
r.Case<Dog>(d => d.RuleFor(x => x.Barks).LessThan(10));
r.RuleFor(x => x.Name).NotEmpty();
r.Case<Cat>(c => c.RuleFor(x => x.Lives).InclusiveBetween(1, 9));   // IODINE0125
```

## How to fix

Move the `Case` blocks next to each other.
