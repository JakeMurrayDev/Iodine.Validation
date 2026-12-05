# IODINE0030: Unknown rule

Severity: Error

## Cause

A call in a rule chain isn't a builder method (`When`, `Must`, `WithMessage`, ...) and doesn't resolve to a static `[Rule]` method whose first parameter accepts the chain's value type and whose remaining parameters match the arguments. The rule is dropped; the rest of the chain is read.

## Example

```csharp
r.RuleFor(x => x.Quantity).MaximumLength(3);   // IODINE0030: MaximumLength takes a string
```

## How to fix

Use a rule that accepts the value type, or declare one: `[Rule] public static bool IsSku(string value) => ...;` in any static class. Rules from referenced assemblies need their namespace imported with `using`.
