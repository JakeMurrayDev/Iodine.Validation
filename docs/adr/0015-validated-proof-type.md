# 0015. `Validated<T>` proof type

- Status: Accepted (amended by ADR 0036 for equality)
- Date: 2026-12-05

## Context

"Parse, don't validate" (Rust `garde`'s `Valid<T>`, Zod transforms) lets signatures demand already-validated input.

## Decision

```csharp
public readonly struct Validated<T> { public T Value { get; } }

public bool TryValidate(in T value, out Validated<T> validated, out ValidationResult result);   // generated

if (!validator.TryValidate(cmd, out var valid, out var result)) return result.ToProblem();
await handler.Handle(valid);   // Handle(Validated<CreateUser> cmd)
```

- **Only validators can construct it**: `Validator<T>` exposes `protected static Validated<T> Seal(in T)`; generated code (a subclass) calls it. No cross-assembly `internal` tricks.
- A readonly struct wrapper — no extra allocation.
- Not tagged with validator or rule-set identity (`Validated<T, TValidator>` rejected as generic noise).
- Async counterpart via `ValidationResult<T>.TryGetValidated(out Validated<T>)` (ADR 0018).
- Analyzer **info** diagnostic when `T` has public setters: the proof is only as strong as `T`'s immutability (documented).

## Alternatives considered

- Leave out of v1 — small code, but a public API worth committing to early.
