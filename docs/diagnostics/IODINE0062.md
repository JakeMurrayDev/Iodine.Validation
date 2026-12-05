# IODINE0062: Validator can't be resolved

Severity: Error

## Cause

A child or included validator has constructor dependencies, so it has no static `Instance`, and the parent has no field, property or primary-constructor parameter of that validator type to use (ADR 0006).

## Example

```csharp
[Validator]
public sealed partial class AddressValidator(IGeoService geo) : Validator<Address> { ... }

[Validator]
public sealed partial class OrderValidator : Validator<Order>
{
    static void Rules(RuleSet<Order> r) => r.RuleFor(x => x.Address).SetValidator<AddressValidator>();   // IODINE0062
}
```

## How to fix

Take the child as a dependency of the parent, for example `public sealed partial class OrderValidator(AddressValidator address) : Validator<Order>`.
