# IODINE0114: InParallel needs a positive constant

## Trigger

The argument of `InParallel` isn't a constant greater than zero. The generator sizes the window of pending elements at compile time.

## Example

```csharp
r.RuleForEach(x => x.Skus).SkuExists().InParallel(0); // IODINE0114
```

## Fix

Pass a positive constant:

```csharp
r.RuleForEach(x => x.Skus).SkuExists().InParallel(maxDegree: 8);
```
