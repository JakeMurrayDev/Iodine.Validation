# IODINE0041: Lambda captures a variable

Severity: Error

## Cause

An inlined lambda uses a local variable or parameter from the specification, such as the rule set parameter `r` or a block parameter. `Rules` never runs, so these have no value (ADR 0002).

## Example

```csharp
r.When(x => x.IsCompany, c => c.RuleFor(x => x.Vat).Must(v => v != c.ToString()));   // IODINE0041
```

## How to fix

Use only the lambda's own parameters, constants, static members and members of the validator. An instance `Rules` method can also use primary constructor parameters in predicates.
