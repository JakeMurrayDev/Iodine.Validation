# IODINE0100: Rule method must be static

## Trigger

A method marked `[Rule]` is an instance method. Generated validators call rules directly as `RulesClass.Method(value, ...)` (ADR 0017), so there is no instance to call it on.

## Example

```csharp
public static class SkuRules
{
    [Rule]
    public bool IsSku(string value) => value.Length == 8; // IODINE0100
}
```

## Fix

Make the method `static`:

```csharp
[Rule]
public static bool IsSku(string value) => value.Length == 8;
```

For a check that needs services, use `Must(...)` with an instance method of the validator instead (ADR 0002).
