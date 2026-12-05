# IODINE0063: Include cycle

Severity: Error

## Cause

Validators include each other in a cycle (including a validator that includes itself), which would recurse forever (ADR 0011).

## Example

```csharp
[Validator]
public sealed partial class AValidator : Validator<Order> { static void Rules(RuleSet<Order> r) => r.Include<BValidator>(); }

[Validator]
public sealed partial class BValidator : Validator<Order> { static void Rules(RuleSet<Order> r) => r.Include<AValidator>(); }   // IODINE0063
```

## How to fix

Move the shared rules into a third validator that both include.
