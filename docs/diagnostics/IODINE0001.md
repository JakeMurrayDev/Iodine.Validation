# IODINE0001: Validator must be partial

Severity: Error

## Cause

A `[Validator]` class, or a type that contains it, isn't declared `partial`. The generator adds the validation methods to the class (and re-declares every containing type), so all of them must be partial. No code is generated for the validator.

## Example

```csharp
[Validator]
public sealed class OrderValidator : Validator<Order>   // IODINE0001
{
    static void Rules(RuleSet<Order> r) => r.RuleFor(x => x.Sku).NotEmpty();
}
```

## How to fix

Add `partial` to the validator and to every type that contains it: `public sealed partial class OrderValidator`.
