# 0014. `Case<T>` for C# unions and class hierarchies

- Status: Accepted
- Date: 2026-12-05

## Decision

```csharp
r.RuleFor(x => x.Payment)                 // union Payment(Card, BankTransfer, Cash)
 .Case<Card>(c => c.SetValidator<CardValidator>())
 .Case<BankTransfer>(b => b.RuleFor(t => t.Iban).NotEmpty())
 .Case<Cash>(_ => { });

// validator for a union type itself
static void Rules(RuleSet<Payment> r) { r.Case<Card>(...); r.Case<BankTransfer>(...); }
```

Emission strategy:
- `[Union]` type **with** `TryGetValue(out T)` ⇒ `if (u.TryGetValue(out Card c))` — no boxing.
- `[Union]` type **without** it ⇒ `u.Value is Card c` (keyword unions already box value-type cases at construction).
- Non-union base type/interface ⇒ `is T` type test (replaces FluentValidation's `SetInheritanceValidator`).
- Cases become a `switch`/`if-else` chain; at most one runs.

Rules:
- **Exhaustiveness (unions only):** missing case types produce an analyzer warning listing them; acknowledge with `.Case<X>(_ => { })`. A `Case<>` on a non-case type is a compile error.
- **Paths are transparent:** cases add no segment (`Payment.Number`).
- Null/default union ⇒ skipped unless `NotNull()`.

## Alternatives considered

- Unions only, hierarchies later — same generated shape, negligible savings.

## Consequences

- Protobuf `oneof` gets an enum-based equivalent (ADR 0021).
