# 0018. Async validation and opt-in parallelism

- Status: Accepted (implemented after the sync core, before 1.0 — ADR 0003)
- Date: 2026-12-05

## Context

C# async methods cannot take `in`/`ref`/`out` parameters, so async entry points take `T` by value and cannot use `out`.

## Decision

```csharp
[Rule(Message = "{DisplayName} is already registered.")]
static async ValueTask<bool> EmailIsFree(string email, CancellationToken ct) => ...;

r.RuleFor(x => x.Email).NotEmpty().EmailAddress().MustAsync(EmailIsFree);
```

1. **Async-ness is inferred and propagates** — a validator is async if it has any async rule or nests/includes an async validator.
   - Sync validators implement `IValidator<T>` **and** `IAsyncValidator<T>` (async wraps the sync result; no allocation).
   - Async validators implement **only** `IAsyncValidator<T>` — no sync `Validate`, so sync-over-async is a compile error rather than FluentValidation's runtime exception.
2. **Generated methods** — `ValueTask<ValidationResult> ValidateAsync(T, Sets = Default, CancellationToken = default)`, `ValueTask<bool> IsValidAsync(T, CancellationToken = default)`, `ValueTask<ValidationResult<T>> TryValidateAsync(...)` with `ValidationResult<T>.TryGetValidated(out Validated<T>)`.
3. **Ordering** — all sync rules run first, inline. Async rules are **skipped if any sync Error occurred** (no I/O for already-invalid input); opt out per rule with `.EvenIfInvalid()`.
4. **Sequential by default** — `DbContext` is not thread-safe; predictable ordering.
5. **`CancellationToken` is mandatory** in async rule signatures (compile error otherwise).
6. When all async rules are skipped, the `ValueTask` completes synchronously, allocation-free.

### Opt-in parallelism

```csharp
r.Parallel(r =>
{
    r.RuleFor(x => x.Email).MustAsync(EmailIsFree);
    r.RuleFor(x => x.Vat).MustAsync(VatIsValidAtVies);
});
// or [Validator(AsyncExecution = AsyncExecution.Parallel)]
r.RuleForEach(x => x.Lines).MustAsync(SkuExists).InParallel(maxDegree: 8);
```

- **Start-then-await, no `Task.WhenAll`** — the rule count per block is known at compile time; each `ValueTask` is started into a local, then each is awaited exactly once in declaration order.
- **Deterministic error order** — declaration order regardless of completion order.
- **Collections** — `InParallel(maxDegree)` holds pending `ValueTask`s in an `ArrayPool` buffer; without it, elements run sequentially.
- **Cancellation** — by default all started rules complete (all errors collected). Under `StopOnFirstFailure`, the first failure cancels the rest via a linked `CancellationTokenSource`, allocated only in that mode.
- **Guardrail** — analyzer info when a parallel block uses instance async rules on a validator with a `DbContext`-like scoped dependency.

## Alternatives considered

- Sync+async everywhere, sync throws when async rules exist (FluentValidation) — runtime trap.
- Parallel by default — unsafe with shared scoped services.
