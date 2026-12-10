# 0036. Equality on public structs

- Status: Accepted
- Date: 2026-12-11
- Amends: ADR 0004 (`ValidationResult`), ADR 0007 (`ValidationError`), ADR 0015 (`Validated<T>`), ADR 0016 (`RuleArg`)

## Context

`ValidationResult`, `ValidationResult<T>`, `ValidationError`, `Valid`, `Validated<T>` and `RuleArg` are `readonly struct`s that only had the default `ValueType.Equals`. That boxes the argument and compares fields through reflection, so `EqualityComparer<T>.Default`, `==` in user code, dictionary keys and test assertions were slow, allocated, and behaved differently on each type. A UI that keeps the last result and re-renders only when it changes needs a cheap comparison that allocates nothing.

## Decision

Each of the six structs implements `IEquatable<Self>`, overrides `Equals(object)` and `GetHashCode`, and declares `==` and `!=`:

| Type | Equal when |
|---|---|
| `ValidationResult` | Both have no issues, or both hold the same issues instance (reference equality). |
| `Valid` | Both have no warnings, or both hold the same warnings instance. |
| `ValidationResult<T>` | The results are equal, and the values are equal by `EqualityComparer<T>.Default`. |
| `Validated<T>` | The values are equal by `EqualityComparer<T>.Default`. |
| `ValidationError` | The paths are equal (ordinal), the descriptor is the same instance, and the attempted values are equal by `object.Equals`. |
| `RuleArg` | The names are equal (ordinal) and the values are equal by `object.Equals`. |

- **Issues compare by reference.** An issues array is immutable once a result owns it, so the same instance means the same issues. Comparing item by item would cost O(n) on every comparison and suggest that two separate validations can be told apart by content, which a UI shouldn't rely on. Two valid results are always equal, and so are two invalid results from one validation. A descriptor reuses its single-issue result for the same literal path, so a repeated identical single failure compares equal too.
- **Descriptors compare by reference.** A descriptor is a `static readonly` per rule call site (ADR 0007), so reference equality is identity of the rule.
- **Hash codes are consistent with equality** and use `RuntimeHelpers.GetHashCode` for the reference parts, so hashing never calls a user `GetHashCode` on issues.
- Comparing through `EqualityComparer<T>.Default` allocates 0 B, asserted by tests.
- **A policy test** (`StructEqualityTests`) reads the shipped assemblies and fails when a public, non-ref struct lacks `IEquatable<Self>`, the two overrides or the operators. Exemptions are listed with their reasons:
  - `ErrorCollector`: a mutable buffer threaded by `ref` through generated code (ADR 0006); equality has no meaning.
  - `ParallelJoin` and `ParallelWindow`: mutable state of a running parallel block (ADR 0027), used only by generated code.

## Alternatives considered

- **Element-wise equality of issues**: content equality across validations, at O(n) per comparison and an `object.Equals` per attempted value. Can be added later as a separate comparer without changing these semantics.
- **Records (`record struct`)**: synthesized equality compares every field with `EqualityComparer<T>.Default`, which would compare the issues array by reference anyway, and records add `ToString`, `Deconstruct` and `with` that the types don't want in their public API.
- **No operators**: `IEquatable<T>` alone is enough for collections, but `==` is what UI code writes, and CA1815 expects both.

## Consequences

- New public API on the six types: `Equals(Self)`, `Equals(object)`, `GetHashCode`, `op_Equality`, `op_Inequality`.
- A new public struct must implement equality or be added to the exemptions with a reason.
- `default(ValidationResult) == ValidationResult` from a passing validation is `true`.
