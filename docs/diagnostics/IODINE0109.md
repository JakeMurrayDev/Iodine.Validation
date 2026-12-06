# IODINE0109: MustAsync check isn't async

## Trigger

The check passed to `MustAsync` returns `bool`. `MustAsync` makes the validator async, which it shouldn't become for a synchronous check.

## Example

```csharp
r.RuleFor(x => x.Email).MustAsync((email, ct) => email.Contains('@')); // IODINE0109
```

## Fix

Use `Must` for a synchronous check:

```csharp
r.RuleFor(x => x.Email).Must(email => email.Contains('@'));
```
