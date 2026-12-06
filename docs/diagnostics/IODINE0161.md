# IODINE0161: OneOf handles a case twice

Severity: Error

## Cause

Two `When` calls of the same `OneOf` name the same case, or two members with the same value (ADR 0030).

## Example

```csharp
r.OneOf(x => x.PaymentCase)
    .When(Order.PaymentOneofCase.Card, p => p.RuleFor(x => x.Card).NotNull())
    .When(Order.PaymentOneofCase.Card, p => p.RuleFor(x => x.Card.CardNumber).NotEmpty());   // IODINE0161
```

## How to fix

Merge the blocks into a single `When`.
