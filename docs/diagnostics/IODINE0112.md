# IODINE0112: Parallel execution has no async rules

## Trigger

A `Parallel` block, or `[Validator(AsyncExecution = AsyncExecution.Parallel)]`, covers no async rules or async child validators. Parallel execution only changes how async rules run, so it has no effect. This is a warning.

## Example

```csharp
r.Parallel(p => p.RuleFor(x => x.Name).NotEmpty()); // IODINE0112
```

## Fix

Remove the block or the attribute setting, or add the async rules it was meant for.

```csharp
r.RuleFor(x => x.Name).NotEmpty();
```
