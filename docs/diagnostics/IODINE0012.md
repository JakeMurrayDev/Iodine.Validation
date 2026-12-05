# IODINE0012: Rule block must be a lambda

Severity: Error

## Cause

The rules argument of `When`, `Unless` or `RuleSet` isn't a lambda with one parameter. The generator reads the lambda body like the body of `Rules`, so it must be written inline.

## Example

```csharp
r.When(x => x.IsCompany, CompanyRules);   // IODINE0012
```

## How to fix

Write the rules inline: `r.When(x => x.IsCompany, c => c.RuleFor(x => x.Vat).NotEmpty());`.
