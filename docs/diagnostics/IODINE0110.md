# IODINE0110: Must check is async

## Trigger

The check passed to `Must` returns `ValueTask<bool>`. `Must` doesn't await, so the check would never run as intended.

## Example

```csharp
r.RuleFor(x => x.Email).Must(Accounts.EmailIsFree); // IODINE0110
```

## Fix

Use `MustAsync`, which awaits the check and passes it the cancellation token:

```csharp
r.RuleFor(x => x.Email).MustAsync(Accounts.EmailIsFree);
```
