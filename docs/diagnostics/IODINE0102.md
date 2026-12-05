# IODINE0102: Rule method must have a value parameter

## Trigger

A method marked `[Rule]` has no parameters. The first parameter of a rule is the value to validate; further parameters are rule arguments (ADR 0017).

## Example

```csharp
public static class FlagRules
{
    [Rule]
    public static bool AlwaysValid() => true; // IODINE0102
}
```

## Fix

Declare the value to validate as the first parameter:

```csharp
[Rule]
public static bool IsTrue(bool value) => value;
```
