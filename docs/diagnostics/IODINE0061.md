# IODINE0061: Validator validates a different type

Severity: Error

## Cause

A child validator doesn't validate the member's type, or an included validator doesn't validate `T` or a base type or interface of `T`.

## Example

```csharp
r.RuleFor(x => x.Name).SetValidator<AddressValidator>();   // IODINE0061: Name is a string
```

## How to fix

Use a validator of the member type, or select the right member.
