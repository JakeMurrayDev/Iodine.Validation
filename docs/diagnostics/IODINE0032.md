# IODINE0032: IsEnumName needs typeof an enumeration

Severity: Error

## Cause

The first argument of `IsEnumName` isn't written as `typeof(E)` for an enumeration type `E`. The generator reads the type at compile time and checks names with the allocation-free `Enum.TryParse<E>` (ADR 0034).

## Example

```csharp
static readonly Type PlanType = typeof(Plan);

r.RuleFor(x => x.Plan).IsEnumName(PlanType);       // IODINE0032
r.RuleFor(x => x.Plan).IsEnumName(typeof(string)); // IODINE0032
```

## How to fix

Write the enumeration type inline:

```csharp
r.RuleFor(x => x.Plan).IsEnumName(typeof(Plan));
r.RuleFor(x => x.Plan).IsEnumName(typeof(Plan), caseSensitive: false);
```
