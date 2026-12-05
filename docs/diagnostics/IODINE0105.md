# IODINE0105: Rule method must be declared in a non-generic class

## Trigger

A `[Rule]` method is declared in a generic class. Generated validators call rules as `RulesClass.Method(...)`, and the builder stub names the class in `[RuleStub(typeof(RulesClass), ...)]`, so the class can't have type parameters.

## Example

```csharp
public static class RangeRules<T> // IODINE0105
    where T : System.IComparable<T>
{
    [Rule]
    public static bool Positive(T value) => value.CompareTo(default!) > 0;
}
```

## Fix

Make the method generic instead of the class:

```csharp
public static class RangeRules
{
    [Rule]
    public static bool Positive<T>(T value)
        where T : System.IComparable<T> => value.CompareTo(default!) > 0;
}
```
