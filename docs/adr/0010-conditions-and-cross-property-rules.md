# 0010. Conditions precede rules; cross-property comparisons by selector

- Status: Accepted
- Date: 2026-12-05

## Decision

```csharp
r.RuleFor(x => x.VatNumber).When(x => x.IsCompany).NotEmpty().Matches(VatRegex);

r.When(x => x.IsCompany, r =>
{
    r.RuleFor(x => x.CompanyName).NotEmpty();
    r.RuleFor(x => x.VatNumber).NotEmpty();
});
r.Unless(x => x.IsGuest, r => r.RuleFor(x => x.Email).NotEmpty());

r.RuleFor(x => x.End).GreaterThan(x => x.Start);
r.RuleFor(x => x.ConfirmPassword).Equal(x => x.Password);
```

- **Conditions come first** and apply to the whole chain or block; reading order equals execution order. A `.When()` after rules is a compile error.
- Conditions follow ADR 0002 (method group → call, lambda → inlined, no captures), evaluated **once** per chain/block as a plain `if`. Nesting produces nested `if`s.
- Cross-property comparisons take a **selector**; the other value is read directly. `{ComparisonName}` is stored in the descriptor.
- No Go-style `RequiredIf` family; `When(...).NotEmpty()` covers it.

## Alternatives considered

- FluentValidation's trailing `.When()` with `ApplyConditionTo` — familiar but a known source of bugs and confusing to read.
