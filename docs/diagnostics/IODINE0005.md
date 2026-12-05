# IODINE0005: Rules method has an invalid signature

Severity: Error

## Cause

A method named `Rules` doesn't match `static void Rules(RuleSet<T> r)`: it's an instance method, returns a value, is generic, has more or fewer parameters, takes the parameter by reference, or uses a `RuleSet` of a type other than the validated type. The method isn't read.

## Example

```csharp
[Validator]
public sealed partial class OrderValidator : Validator<Order>
{
    void Rules(RuleSet<Order> r) { }   // IODINE0005: not static
}
```

## How to fix

Change the declaration to `static void Rules(RuleSet<Order> r)`.
