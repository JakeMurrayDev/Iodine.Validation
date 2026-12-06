# IODINE0160: OneOf doesn't handle every case

Severity: Warning

## Cause

A `OneOf` has no `When` for some members of its case enumeration and no `Otherwise` (ADR 0030). The `None` member of a protobuf `*OneofCase` enumeration needs no handling; every member of any other enumeration does.

## Example

```csharp
r.OneOf(x => x.PaymentCase)
    .When(Order.PaymentOneofCase.Card, p => p.RuleFor(x => x.Card.CardNumber).Length(16, 16));   // IODINE0160: BankTransfer, VoucherCode
```

## How to fix

Add a `When` for each listed case, even one with an empty block (`p => { }`) for a case that needs no rules. Or end the chain with `Otherwise(...)` to cover the rest.
