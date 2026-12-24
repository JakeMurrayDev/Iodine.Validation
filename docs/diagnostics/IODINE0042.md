# IODINE0042: Invalid predicate

Severity: Error

## Cause

The argument of `Must`, `When` or `Unless` isn't a lambda or a method group, or the method group doesn't resolve to a method that returns `bool` with the right parameters. Use a static method or, in an instance `Rules` declaration, an instance method on the validator (ADR 0042). `Must` on a chain accepts `(value)` or `(instance, value)`; object-level `Must`, `When` and `Unless` accept `(instance)`.

## Example

```csharp
public static readonly Func<string, bool> IsSku = s => s.Length == 8;

r.RuleFor(x => x.Sku).Must(IsSku);   // IODINE0042: a delegate field, not a method
```

## How to fix

Pass a lambda or a method group: `Must(s => s.Length == 8)` or `Must(SkuRules.IsSku)`.
