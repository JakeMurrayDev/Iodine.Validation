# IODINE0060: Type is not a validator in this compilation

Severity: Error

## Cause

The type argument of `SetValidator<TValidator>()` or `Include<TValidator>()` isn't a `[Validator]` class deriving from `Validator<T>` in the same project.

## Example

```csharp
r.RuleFor(x => x.Address).SetValidator<Address>();   // IODINE0060
```

## How to fix

Pass a validator declared in this project, such as `SetValidator<AddressValidator>()`.
