# IODINE0004: Validator has no Rules method

Severity: Error

## Cause

A `[Validator]` class doesn't declare a `Rules` method. Every validator declares its rules in `static void Rules(RuleSet<T> r)` (ADR 0016).

## Example

```csharp
[Validator]
public sealed partial class OrderValidator : Validator<Order>   // IODINE0004
{
}
```

## How to fix

Declare `static void Rules(RuleSet<Order> r) { ... }`. An empty body is allowed.
