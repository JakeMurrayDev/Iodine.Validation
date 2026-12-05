# IODINE0003: Validator must derive from Validator<T>

Severity: Error

## Cause

A `[Validator]` class doesn't derive from `Iodine.Validation.Validator<T>`, so the generator doesn't know which type it validates. No code is generated for the validator.

## Example

```csharp
[Validator]
public sealed partial class OrderValidator   // IODINE0003
{
    static void Rules(RuleSet<Order> r) { }
}
```

## How to fix

Derive from `Validator<T>` for the validated type: `public sealed partial class OrderValidator : Validator<Order>`.
