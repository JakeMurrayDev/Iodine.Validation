# IODINE0120: Case type is not a case of the union

Severity: Error

## Cause

A `Case<T>` block on a union names a type that isn't one of the union's case types. The case types of a union are the parameter types of its public single-parameter constructors (ADR 0004, 0028). The block is dropped.

## Example

```csharp
public union Payment(Card, Cash);

r.RuleFor(x => x.Payment).Case<BankTransfer>(b => b.RuleFor(t => t.Iban).NotEmpty());   // IODINE0120
```

## How to fix

Name one of the case types listed in the message, or add the type to the union.
