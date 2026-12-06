# IODINE0111: Statement not allowed in a parallel block

## Trigger

A `Parallel` block contains something other than `RuleFor`, `RuleForEach` and `RuleForEachValue` chains. The chains of a block start together and are joined in declaration order; conditions, rule sets, includes and object-level rules don't fit that shape (ADR 0027).

## Example

```csharp
r.Parallel(p =>
{
    p.RuleFor(x => x.Email).MustAsync(Accounts.EmailIsFree);
    p.When(x => x.IsCompany, c => c.RuleFor(x => x.Vat).VatIsValid()); // IODINE0111
});
```

## Fix

Put the condition on the chain, or move the statement outside the block:

```csharp
r.Parallel(p =>
{
    p.RuleFor(x => x.Email).MustAsync(Accounts.EmailIsFree);
    p.RuleFor(x => x.Vat).When(x => x.IsCompany).VatIsValid();
});
```
