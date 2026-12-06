# IODINE0164: Otherwise must be the last call of OneOf

Severity: Error

## Cause

A `OneOf` has a `When` after `Otherwise`, or more than one `Otherwise` (ADR 0030). `Otherwise` covers the cases that no `When` handles, so it must come after every `When`.

## Example

```csharp
r.OneOf(x => x.PaymentCase)
    .Otherwise(p => { })
    .When(Order.PaymentOneofCase.Card, p => { });   // IODINE0164
```

## How to fix

Move `Otherwise` to the end of the chain and keep one.
