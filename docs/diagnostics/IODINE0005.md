# IODINE0005: Rules method has an invalid signature

Severity: Error

## Cause

A method named `Rules` has an invalid signature. It returns a value, is generic, has more or fewer parameters, takes the parameter by reference, or uses a `RuleSet` of a type other than the validated type. The method isn't read.

## Example

```csharp
[Validator]
public sealed partial class OrderValidator : Validator<Order>
{
    void Rules(ref RuleSet<Order> r) { }   // IODINE0005
}
```

## How to fix

Use `void Rules(RuleSet<Order> r)` or `static void Rules(RuleSet<Order> r)`.
