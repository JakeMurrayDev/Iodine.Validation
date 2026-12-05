# IODINE0106: Rule method must be public or internal

## Trigger

A `[Rule]` method is `private`, `protected` or `private protected`. Generated validators call rules directly from other types, so the method must be visible to them.

## Example

```csharp
public static class SkuRules
{
    [Rule]
    private static bool IsSku(string value) => value.Length == 8; // IODINE0106
}
```

## Fix

Make the method `public` (usable from other assemblies) or `internal` (usable in this assembly only):

```csharp
[Rule]
internal static bool IsSku(string value) => value.Length == 8;
```

The generated builder method is public only when both the rule and its class are public.
