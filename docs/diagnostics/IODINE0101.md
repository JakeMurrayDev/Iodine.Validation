# IODINE0101: Rule method must return bool or ValueTask<bool>

## Trigger

A method marked `[Rule]` returns something other than `bool` or `ValueTask<bool>`. A rule returns `true` when the value is valid and `false` when it isn't (ADR 0017). An async rule returns `ValueTask<bool>` and takes a trailing `CancellationToken` (ADR 0018, [IODINE0108](IODINE0108.md)).

## Example

```csharp
public static class SkuRules
{
    [Rule]
    public static string? CheckSku(string value) => value.Length == 8 ? null : "bad"; // IODINE0101
}
```

## Fix

Return `bool`, and put the message in the attribute:

```csharp
[Rule(Message = "{DisplayName} must be a valid SKU.")]
public static bool IsSku(string value) => value.Length == 8;
```
