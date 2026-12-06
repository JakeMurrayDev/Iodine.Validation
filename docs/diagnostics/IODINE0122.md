# IODINE0122: Duplicate case

Severity: Error

## Cause

Two `Case` blocks of the same switch name the same type. Only the first could ever run. The second block is dropped.

## Example

```csharp
r.Case<Dog>(d => d.RuleFor(x => x.Barks).LessThan(10));
r.Case<Dog>(d => d.RuleFor(x => x.Name).NotEmpty());   // IODINE0122
```

## How to fix

Merge the two blocks into one.
