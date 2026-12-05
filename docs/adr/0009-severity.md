# 0009. Severity: Error, Warning, Info

- Status: Accepted (amends ADR 0004's internal representation)
- Date: 2026-12-05

## Context

Warnings ("weak password, accepted") must be reportable on a *valid* result. ADR 0004's original "null invalid ⇒ valid" representation couldn't carry them.

## Decision

- Three levels: `Error`, `Warning`, `Info`, set per rule with `.WithSeverity(...)`, fixed at generation time, stored in the `RuleDescriptor`.
- `ValidationResult` holds a nullable `Issues` instance: `null` ⇒ no issues ⇒ zero allocation. `IsValid` ⇔ no Error-severity issue.
- Union cases: **Valid** (may expose `Warnings`) and **Invalid** (≥1 Error).
- `IsValid(in T)` **does not evaluate** Warning/Info rules.
- Object-level skip (ADR 0008) and stop-on-first-failure trigger on Errors only.

## Alternatives considered

- No severity in v1 — simpler, but ZeroAlloc.Validation, Sannr and FluentValidation all offer it, and retrofitting would break the result type.

## Consequences

- `Errors` contains all issues; each carries its `Severity`. Shaping helpers (ADR 0020) filter as appropriate (e.g. `ToProblem()` defaults to Errors only).
