# IODINE0010: Statement not allowed in Rules

Severity: Error

## Cause

`Rules` (or a `When`, `Unless` or `RuleSet` block) contains a statement other than a call on the rule set: a local variable, `if`, a loop, `try`, a local function, and so on. `Rules` never runs, so such statements have no meaning (ADR 0016). The statement is ignored; the rest of `Rules` is read.

## Example

```csharp
static void Rules(RuleSet<Order> r)
{
    var max = 100;                                   // IODINE0010
    r.RuleFor(x => x.Sku).MaximumLength(100);
}
```

## How to fix

Use constants or static members for shared values, `When`/`Unless` or `RuleSet` for branching, and `Include` for reuse.
