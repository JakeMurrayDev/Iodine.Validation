# IODINE0163: OneOf case must be a constant

Severity: Error

## Cause

The first argument of a `OneOf(...).When(...)` isn't a named member of the case enumeration (ADR 0030). Cases are lowered to comparisons at compile time, so a field, a variable or a cast number can't be used.

## Example

```csharp
static readonly Order.PaymentOneofCase Card = Order.PaymentOneofCase.Card;

r.OneOf(x => x.PaymentCase).When(Card, p => { });   // IODINE0163
```

## How to fix

Name the member directly: `When(Order.PaymentOneofCase.Card, ...)`.
