# 0016. The Rules contract

- Status: Accepted (amended by ADR 0036 for `RuleArg` equality)
- Date: 2026-12-05

## Decision

Everything outside this contract is a **compile error** with an `IODINE####` diagnostic and a docs page (`docs/diagnostics/IODINE####.md`). Nothing is silently ignored.

1. **Shape** — exactly one `static void Rules(RuleSet<T> r)`; class is `sealed partial`, derives `Validator<T>`, has `[Validator]`. Violations have code fixes.
2. **Body** — only expression statements invoking members on `r` or on a block parameter (`When`, `Unless`, `RuleSet`, `Case`, `Parallel`). No locals, `if`, loops, `try`, or helper-method calls. Reuse via `Include`; branching via `When`/`RuleSet`.
3. **Selectors** — member-access chains only (properties/fields). Nested chains (`x.Address.City`) are null-guarded: a null intermediate skips the chain. No method calls in selectors.
4. **Rule arguments** — one of:
   - a **constant** (folded into the descriptor);
   - a **static member** (`static readonly` field/property, `[GeneratedRegex]` method) — read once at descriptor initialisation;
   - a **selector** (cross-property comparison, ADR 0010).
   Instance-dependent logic belongs in `Must`.
5. **Lambdas** — inlined; may reference only their parameter and validator members (ADR 0002).
6. **`RuleSet<T>`** has no public constructor and `[EditorBrowsable]` stub members — `Rules` cannot run even if called.

## Alternatives considered

- Allow `if`/`foreach` over build-time constants in `Rules` — rarely useful, much harder generator.
