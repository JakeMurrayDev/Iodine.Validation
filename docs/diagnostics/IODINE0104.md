# IODINE0104: Rule method must be declared in a top-level class

## Trigger

A `[Rule]` method is declared in a class nested inside another type. Extension methods, which the generator emits for each rule, must live in a top-level static class, and the companion class is generated next to the rule class.

## Example

```csharp
public static class Rules
{
    public static class Sku // IODINE0104
    {
        [Rule]
        public static bool IsSku(string value) => value.Length == 8;
    }
}
```

## Fix

Move the rules to a top-level static class:

```csharp
public static class SkuRules
{
    [Rule]
    public static bool IsSku(string value) => value.Length == 8;
}
```
