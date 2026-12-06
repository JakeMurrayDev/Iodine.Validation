# IODINE0113: InParallel requires RuleForEach

## Trigger

`InParallel` is called on a `RuleFor` chain. It sets how many collection elements are validated at once, so it needs a `RuleForEach` chain.

## Example

```csharp
r.RuleFor(x => x.Email).MustAsync(Accounts.EmailIsFree).InParallel(4); // IODINE0113
```

## Fix

Remove `InParallel`, or use `RuleForEach` on a collection. To run several property chains at once, use a `Parallel` block:

```csharp
r.RuleForEach(x => x.Skus).SkuExists().InParallel(4);
```
