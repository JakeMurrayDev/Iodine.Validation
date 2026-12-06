# IODINE0060: Type is not a validator

Severity: Error

## Cause

The type argument of `SetValidator<TValidator>()` or `Include<TValidator>()` isn't a `[Validator]` class deriving from `Validator<T>`. A validator from a referenced assembly qualifies when the Iodine.Validation generator built it, so it has the generated `Sets` enumeration and `ValidateInto` method.

## Example

```csharp
r.RuleFor(x => x.Address).SetValidator<Address>();   // IODINE0060
```

## How to fix

Pass a validator, such as `SetValidator<AddressValidator>()`. The validator can be declared in this project or in a referenced assembly.
