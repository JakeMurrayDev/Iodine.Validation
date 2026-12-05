# IODINE0107: Rule parameter must not be passed by reference

## Trigger

A parameter of a `[Rule]` method is declared `ref`, `out` or `ref readonly`. Rules only read their value and arguments; generated validators pass members and constants, which can't be passed by reference.

## Example

```csharp
public static class CounterRules
{
    [Rule]
    public static bool Below(ref int value, int max) => value < max; // IODINE0107
}
```

## Fix

Pass the parameter by value, or with `in` for a large struct (ADR 0017):

```csharp
[Rule]
public static bool Below(in int value, int max) => value < max;
```
