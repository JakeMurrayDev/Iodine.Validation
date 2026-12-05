# IODINE0103: Rule method must be declared in a static class

## Trigger

A `[Rule]` method is declared in a class that isn't `static`. The generator emits the rule's builder method as an extension method in a companion static class (`{Class}RuleBuilderExtensions`), and rules are grouped in static classes so they carry no state (ADR 0017).

## Example

```csharp
public class SkuRules // IODINE0103
{
    [Rule]
    public static bool IsSku(string value) => value.Length == 8;
}
```

## Fix

Declare the class `static`:

```csharp
public static class SkuRules
{
    [Rule]
    public static bool IsSku(string value) => value.Length == 8;
}
```
