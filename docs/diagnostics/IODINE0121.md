# IODINE0121: Case type doesn't derive from the value type

Severity: Error

## Cause

A `Case<T>` block on a type that isn't a union names a type that doesn't derive from or implement the value type, so the type test could never match. The value type itself isn't a case either: put rules for every value outside the `Case` blocks. The block is dropped.

## Example

```csharp
r.RuleFor(x => x.Pet).Case<Bike>(b => b.RuleFor(x => x.Gears).GreaterThan(0));   // IODINE0121: Bike isn't an Animal
```

## How to fix

Name a class derived from the value type, or a type that implements the value's interface.
