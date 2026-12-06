# IODINE0108: Async check must take a CancellationToken

## Trigger

An async `[Rule]` method, or a method group passed to `MustAsync`, returns `ValueTask<bool>` but its last parameter isn't a `CancellationToken`. Async checks receive the token passed to `ValidateAsync`, so they can stop work that is no longer needed (ADR 0018).

## Example

```csharp
public static class Accounts
{
    [Rule(Message = "{DisplayName} is already registered.")]
    public static ValueTask<bool> EmailIsFree(string email) => ...; // IODINE0108
}
```

## Fix

Add a trailing `CancellationToken` and pass it on to the I/O you start. The generated builder method leaves the token out, so the call site doesn't change:

```csharp
[Rule(Message = "{DisplayName} is already registered.")]
public static ValueTask<bool> EmailIsFree(string email, CancellationToken cancellationToken) => ...;

r.RuleFor(x => x.Email).EmailIsFree();
```
