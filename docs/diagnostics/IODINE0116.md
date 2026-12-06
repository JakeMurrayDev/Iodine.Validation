# IODINE0116: Parallel async rules may share a database context

## Trigger

An async check that uses the validator's own members runs in parallel (`Parallel` block, `AsyncExecution.Parallel` or `InParallel`), and the validator has a `DbContext` or `IDbConnection` dependency. Those types don't support concurrent operations, so parallel checks that share one can fail at run time. This is informational.

## Example

```csharp
[Validator(Lifetime = ValidatorLifetime.Scoped)]
public sealed partial class OrderValidator(ShopContext shop) : Validator<Order>
{
    static void Rules(RuleSet<Order> r) =>
        r.RuleForEach(x => x.Skus).MustAsync(SkuExists).InParallel(8); // IODINE0116

    private ValueTask<bool> SkuExists(string sku, CancellationToken ct) => ...;
}
```

## Fix

Validate the elements sequentially, or give each check its own context (for example from an `IDbContextFactory<T>`):

```csharp
r.RuleForEach(x => x.Skus).MustAsync(SkuExists);
```
