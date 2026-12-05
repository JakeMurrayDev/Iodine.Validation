# 0008. Execution modes and cascade defaults

- Status: Accepted
- Date: 2026-12-05

## Decision

1. **Two entry points**
   - `ValidationResult Validate(in T, Sets sets = Sets.Default)` — collects all issues.
   - `bool IsValid(in T)` — collects nothing, builds no paths, returns on the first Error. (Validot-inspired.)
2. **Within a chain: stop at first failure** (default). `NotNull().MinimumLength(3)` reports only `NotNull` for null. Opt out with `.Cascade(Cascade.Continue)`.
3. **Across chains: continue** (default) — report every invalid property. Opt out with `[Validator(StopOnFirstFailure = true)]`.
4. **Object-level rules are skipped** when any property rule produced an Error (Rust `skip_on_field_errors`, M.E.V behaviour). Opt out with `.EvenIfPropertiesInvalid()`.
5. Modes are resolved at **generation time** — each produces distinct straight-line code; no runtime mode flags on the hot path.

## Alternatives considered

- Single `Validate` with FluentValidation's continue-everywhere defaults — slower for yes/no checks and invites null-dereferences in inlined lambdas after a failed null check.

## Consequences

- Severity interacts with these rules: only Errors trigger skips and stops (ADR 0009).
