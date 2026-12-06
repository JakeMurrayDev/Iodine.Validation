# IODINE0180: Validated endpoint type has no validator

Severity: Warning

## Cause

An endpoint calls `Validate<T>()` from Iodine.Validation.AspNetCore, but no type in the compilation or its references implements `IValidator<T>` (or derives from `Validator<T>`). The endpoint filter resolves `IValidator<T>` on every request, so each request would fail instead of being validated (ADR 0012: no silent no-ops).

## Example

```csharp
public sealed record Order(string Sku);

app.MapPost("/orders", (Order order) => "ok").Validate<Order>();   // IODINE0180
```

## How to fix

Declare a validator for the type and register it with `AddIodineValidators()`:

```csharp
[Validator]
public sealed partial class OrderValidator : Validator<Order>
{
    static void Rules(RuleSet<Order> r) => r.RuleFor(x => x.Sku).NotEmpty();
}
```

Or remove `Validate<T>()` if the endpoint shouldn't validate the type.
