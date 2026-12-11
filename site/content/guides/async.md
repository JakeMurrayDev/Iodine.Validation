# Async validation

Async rules let a validator call a database or a remote service, and the generator infers which validators are async and exposes only async methods on them.

## Async rules

An async rule is a `[Rule]` method that returns `ValueTask<bool>` and takes a `CancellationToken` as its last parameter:

```csharp
public static class Accounts
{
    [Rule(Message = "{DisplayName} is already registered.")]
    public static async ValueTask<bool> EmailIsFree(string? email, CancellationToken cancellationToken)
    {
        // query your store here
        await Task.Yield();
        return email != "taken@example.com";
    }
}
```

Use it like any other rule, or pass it to `MustAsync`:

```csharp
r.RuleFor(x => x.Email).NotEmpty().EmailAddress().EmailIsFree();
r.RuleFor(x => x.Email).NotEmpty().EmailAddress().MustAsync(Accounts.EmailIsFree);
```

`MustAsync` also takes a lambda, `(value, ct)` or `(instance, value, ct)`. The `CancellationToken` is required ([IODINE0108](/diagnostics/IODINE0108)). `Must` with an async check is [IODINE0110](/diagnostics/IODINE0110), and `MustAsync` with a sync one is [IODINE0109](/diagnostics/IODINE0109). Object-level rules can't be async ([IODINE0117](/diagnostics/IODINE0117)).

## Async validators

A validator is async when it has an async rule, or when it nests or includes an async validator. You don't mark it; the generator works it out.

An async validator has only async methods:

```csharp
ValidationResult result = await SignupValidator.Instance.ValidateAsync(signup, cancellationToken: ct);
bool ok = await SignupValidator.Instance.IsValidAsync(signup, ct);

ValidationResult<Signup> outcome = await SignupValidator.Instance.TryValidateAsync(signup, ct);
if (outcome.TryGetValidated(out Validated<Signup> valid))
{
    await handler.HandleAsync(valid);
}
```

`ValidateAsync` takes rule sets: `ValidateAsync(signup, SignupValidator.Sets.Default, ct)`. It implements `IAsyncValidator<T>` but not `IValidator<T>`, so calling sync validation on an async validator is a compile error, not a runtime exception.

Sync validators implement `IAsyncValidator<T>` too. Their async methods wrap the sync result without allocating, so code that depends on `IAsyncValidator<T>` works with every validator.

## Order and the async gate

An async validator runs in three passes:

1. every chain without an async rule, in declaration order;
2. every chain with an async rule, and every async child or include, in declaration order;
3. object-level rules.

Each chain runs whole, so its sync rules still guard its async rule. In `NotEmpty().EmailAddress().EmailIsFree()`, the lookup never sees an empty or malformed email.

Async rules run only while **no sync error has been collected**, anywhere in the object graph. If the request is already invalid, no I/O happens. Warnings and async failures don't close this gate.

To run a chain's async rules even when other members are invalid, add `EvenIfInvalid()` to that chain:

```csharp
r.RuleFor(x => x.Vat).VatIsValid().EvenIfInvalid();
```

`EvenIfInvalid` on a chain without async rules is a warning ([IODINE0115](/diagnostics/IODINE0115)).

Because of the passes, errors from sync chains come before errors from async chains in the result, whatever order you declared them in.

## Sequential by default

Async rules run one after another by default. That's safe with services that don't support concurrent use, such as an EF Core `DbContext`, and gives a predictable order.

## Parallel blocks

Wrap chains in `r.Parallel(...)` to start their async rules together:

```csharp
r.RuleFor(x => x.Name).NotEmpty();
r.Parallel(p =>
{
    p.RuleFor(x => x.Email).MustAsync(Accounts.EmailIsFree);
    p.RuleFor(x => x.Vat).VatIsValid();
    p.RuleFor(x => x.Location).SetValidator<LocationValidator>();
});
```

Or make the whole async pass parallel:

```csharp
[Validator(AsyncExecution = AsyncExecution.Parallel)]
public sealed partial class SignupValidator : Validator<Signup> { ... }
```

Each rule is started, then each is awaited in declaration order, so errors appear in declaration order whatever finishes first. There's no `Task.WhenAll`. A parallel block may contain only `RuleFor` and `RuleForEach` chains ([IODINE0111](/diagnostics/IODINE0111)), and one with no async rules is a warning ([IODINE0112](/diagnostics/IODINE0112)).

Every started rule is awaited. If one throws, the first exception in declaration order is rethrown after all have finished. With `StopOnFirstFailure = true`, the first failure cancels the others through a linked token.

## Parallel collections

`RuleForEach` checks elements one at a time unless you add `InParallel` with a constant maximum degree:

```csharp
r.RuleForEach(x => x.Skus).SkuExists().InParallel(8);
```

`InParallel` works only on `RuleForEach` chains ([IODINE0113](/diagnostics/IODINE0113)) and needs a positive constant ([IODINE0114](/diagnostics/IODINE0114)). Results are merged in element order. If a parallel check uses a validator with a database context dependency, you get an informational note ([IODINE0116](/diagnostics/IODINE0116)).

## Allocation

When every async rule completes synchronously and the input is valid, `ValidateAsync` and `IsValidAsync` allocate nothing in Release builds. When all async rules are skipped by the gate, the returned `ValueTask` completes synchronously. With `StopOnFirstFailure` and a parallel scope, a linked `CancellationTokenSource` is always allocated.

`IsValidAsync` runs the full async validation and reports whether it found an error. Unlike `IsValid`, it doesn't skip warning rules.

## Related decision records

- [0018: Async and parallel](/adr/0018-async-and-parallel)
- [0027: The async execution model](/adr/0027-async-execution-model)
