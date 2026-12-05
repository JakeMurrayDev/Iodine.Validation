# IODINE0002: Validator must be sealed

Severity: Error

## Cause

A `[Validator]` class isn't `sealed`. Validators are sealed so the generated `Validate`, `IsValid` and `TryValidate` methods are non-virtual (ADR 0005, ADR 0016).

## Example

```csharp
[Validator]
public partial class OrderValidator : Validator<Order>   // IODINE0002
{
    static void Rules(RuleSet<Order> r) { }
}
```

## How to fix

Add `sealed`. To share rules between validators, use `r.Include<OtherValidator>()` instead of inheritance.
