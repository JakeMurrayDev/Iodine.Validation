# IODINE0011: Expression is not a call on the rule set

Severity: Error

## Cause

A statement in `Rules` isn't a call chain that starts on the rule set parameter (`r`) or on the parameter of the enclosing block, or it starts with a member the rule set doesn't have. Helper-method calls and calls on the outer `r` from inside a block are also reported.

## Example

```csharp
static void Rules(RuleSet<Order> r)
{
    AddCommonRules(r);                                     // IODINE0011
    r.When(x => x.IsCompany, c => r.RuleFor(x => x.Vat).NotEmpty());   // IODINE0011: use c
}
```

## How to fix

Start every statement with `RuleFor`, `RuleForEach`, `Must`, `When`, `Unless`, `RuleSet` or `Include` on the innermost rule set parameter. Share rules with `Include<TValidator>()`.
