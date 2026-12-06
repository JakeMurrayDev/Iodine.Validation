# 0027. The async execution model

- Status: Accepted
- Date: 2026-12-06
- Supersedes: ADR 0018, as to rule order (decision 3), the scope of `EvenIfInvalid`, and what a parallel block may contain; ADR 0009, as to `IsValidAsync`

## Context

ADR 0018 fixes the async API but leaves the execution model loose. "All sync rules run first" doesn't say what happens to a chain such as `NotEmpty().EmailAddress().MustAsync(EmailIsFree)`, whose sync rules must stay ahead of its async rule. "Skipped if any sync Error occurred" doesn't say whether errors from children and includes count. ADR 0018 also doesn't cover exceptions in parallel blocks or composition across assemblies.

## Decision

1. **Three passes.** An async validator runs:
   - first, every chain without an async rule, plus every include of a sync validator, in declaration order;
   - second, every chain with an async rule, plus every include or child of an async validator, in declaration order. Each chain runs whole, so its sync rules keep their cascade;
   - third, object-level rules, as before.

   So errors from sync chains come before errors from async chains, whatever the declaration order. Conditions are evaluated once, in the first pass.
2. **The gate covers the whole collector.** An async rule runs only while no Error-severity issue from a *synchronous* rule has been collected. That includes issues from children and includes, since they share the collector (ADR 0006). Async failures and warnings don't close the gate. `ErrorCollector.AsyncRulesAllowed` exposes the state.
3. **`EvenIfInvalid` belongs to the chain.** It opens the gate for every async rule of its own chain, and has no effect on child validators. A chain without async rules reports IODINE0115.
4. **Parallel scopes.** A `Parallel` block may contain only `RuleFor` and `RuleForEach` chains (IODINE0111). Sync chains inside a block run in the first pass. Each async unit (chain, async child or include) starts on a fork of the collector, which keeps the gate state from when it started. Units are joined in declaration order. `AsyncExecution.Parallel` makes the whole second pass one scope.
5. **Failures in parallel scopes.** Every started unit is awaited. The first exception, in declaration order, is rethrown after all of them finish. Under `StopOnFirstFailure`, the first unit with an error (in declaration order) cancels the linked token. Later results are discarded, and `OperationCanceledException`s from that cancellation are swallowed.
6. **`InParallel(maxDegree)`** forks one collector per element from the chain's state at its start. It merges results in element order. A collection without `InParallel` runs sequentially, so one element's sync error closes the gate for the next element.
7. **`IsValidAsync` runs the full async validation** and reports whether it found an Error. ADR 0009 lets `IsValid` skip work that can't produce an Error. For async validators the skip saves nothing on valid input, and it would complicate the gate.
8. **Object-level rules stay synchronous** (IODINE0117).
9. **Composition across assemblies.** An async validator emits a public `ValueTask<ErrorCollector> ValidateIntoAsync(T, ErrorCollector, string?, Sets, CancellationToken)` and no `ValidateInto`. A validator from metadata is async when it has `ValidateIntoAsync` and no `ValidateInto`. The collector is passed by value and returned, because async methods can't take `ref`.
10. **Interfaces and DI.** Sync validators also implement `IAsyncValidator<T>` explicitly, wrapping the sync result without allocating. `AddIodineValidators()` registers `IAsyncValidator<T>` for every validator, and `IValidator<T>` only for sync ones.
11. **Allocation-free in optimized builds.** When every async rule completes synchronously and the input is valid, `ValidateAsync` and `IsValidAsync` allocate nothing in Release builds. Debug builds compile async state machines as classes, so the runtime test project builds optimized. `StopOnFirstFailure` with a parallel scope always allocates its linked `CancellationTokenSource` (ADR 0018).

## Alternatives considered

- **Run only the sync rules first, then only the async rules, splitting chains** — breaks the chain cascade: `EmailIsFree` would run on an empty email whose `NotEmpty` failure was collected in another pass.
- **A gate per validator rather than per collector** — a child's sync errors wouldn't stop its parent's I/O, against ADR 0018's "no I/O for already-invalid input".
- **`EvenIfInvalid` per rule** — the extra precision has no use case yet, and the chain-level form keeps the generated code simple.
- **`Task.WhenAll` for parallel scopes** — allocates. The units per scope are known at compile time (ADR 0018).

## Consequences

- Error order for async validators differs from sync declaration order. Tests and documentation must compare paths with this in mind.
- ADR 0002 lets method groups reference instance methods of the validator, but `Rules` is static (ADR 0016), so C# rejects them (CS0120). The emitter and IODINE0116 support instance checks if that changes.
- The runtime gains public, `EditorBrowsable(Never)` helpers for generated code: `AsyncValidation`, `ParallelJoin` and `ParallelWindow`, plus `ErrorCollector.Fork`, `Append` and `AddAsyncFailure`.
