# IODINE0124: Union cases without a Case block

Severity: Warning

## Cause

The `Case` blocks for a union don't name every case type of the union. A value of a missing case would be accepted without any case rules, which is easy to miss when a case is added to the union later (ADR 0014).

## Example

```csharp
public union Payment(Card, BankTransfer, Cash);

r.Case<Card>(c => c.Include<CardValidator>());
r.Case<BankTransfer>(b => b.RuleFor(t => t.Iban).NotEmpty());   // IODINE0124: 'Cash' isn't handled
```

## How to fix

Add a `Case` block for each missing type. Acknowledge a case that needs no rules with `.Case<Cash>(_ => { })`.
