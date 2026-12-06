# IODINE0117: Object-level rules can't be async

## Trigger

`MustAsync` is called on the rule set itself. Object-level rules run after every property rule and are synchronous (ADR 0027).

## Example

```csharp
r.MustAsync((order, ct) => Orders.IsUnique(order, ct)); // IODINE0117
```

## Fix

Put the async check on a property chain; the two-parameter form receives the whole object:

```csharp
r.RuleFor(x => x.Number).MustAsync((order, number, ct) => Orders.IsUnique(order, ct));
```
