# 0023. Automated guardrails over written guidance

- Status: Accepted
- Date: 2026-12-06

## Context

Most code in this repository will be written by agents. Their biggest input is the codebase itself: they copy what they see, including workarounds. Written guidance (AGENTS.md, comments, rule documents) can't be enforced, goes stale, and gives agents a place to justify not doing the right thing. Checks that run in the build can be trusted. The repository is empty, so every guardrail can start with zero existing violations.

## Decision

Effort goes, in order, to: compile-time checks and tests; verification (property-based, differential, runtime); and last, prose. **Every correction becomes an analyzer rule or a test, not a new line of guidance.**

### 1. Banned APIs per layer

`Microsoft.CodeAnalysis.BannedApiAnalyzers` turns each entry into a build error (`RS0030`).

| Layer | File | Bans |
|---|---|---|
| All shipped libraries | `src/BannedSymbols.Shared.txt` | Reflection types (`Assembly`, `MemberInfo` and its subclasses), `System.Reflection.Emit`, expression trees, `Activator`. The `System.Reflection` namespace itself isn't banned because the compiler's generated assembly attributes live there. |
| Runtime (`Iodine.Validation`) | `src/Iodine.Validation/BannedSymbols.txt` | LINQ (`Enumerable`), `Task`/`Task<T>` (use `ValueTask`), `string.Format` |
| Generator | `src/Iodine.Validation.Generator/BannedSymbols.txt` | Non-deterministic sources: clock, `Guid.NewGuid`, `Random`, `Stopwatch` |

`dynamic` and most reflection are already errors through the AOT/trim analyzers (`IsAotCompatible`). File I/O and environment access in the generator are already errors through `EnforceExtendedAnalyzerRules` (`RS1035`).

### 2. Policy tests (`tests/Iodine.Validation.Policy.Tests`)

Run with every `dotnet test`. Each failure message names the file and line and says what to do instead.

- **Project boundaries.** Project references must match an allow-list: the generator references no project; the runtime references only the generator (as an analyzer); integration packages reference only the runtime; nothing in `src/` references `tests/` or `benchmarks/`.
- **Dependency-free core.** Every `PackageReference` that applies to `Iodine.Validation` must be `PrivateAssets="all"`.
- **No comments in C# code.** `//` and `/* */` comments are build failures in `src/`, `tests/` and `benchmarks/`. XML documentation comments are allowed and required on public API. Names, types and tests carry the meaning instead. (Build files may still use XML comments.)
- **No string interpolation in the runtime.** `$"..."` in `src/Iodine.Validation` is a failure: it hides allocations, and the banned-API analyzer can't see the compiler-inserted handler type.
- **No suppressions.** `#pragma warning disable`, `[SuppressMessage]`, `[UnconditionalSuppressMessage]`, `<NoWarn>`, and `.editorconfig` `dotnet_diagnostic.*.severity` downgrades are failures unless listed in `eng/policy/allowed-suppressions.txt`, a reviewed list that starts empty.
- **Feature coverage.** Every `IODINE####` diagnostic must have `docs/diagnostics/IODINE####.md` and a test that mentions its id. Every `[Rule]` method must be mentioned by a unit test and a benchmark. (Both checks find nothing to check until diagnostics and rules exist, and start enforcing automatically when they do.)
- **XML documentation conventions** (Microsoft style), checked on the public and protected API of shipped assemblies from their built documentation files:
  - Properties: get-only ⇒ `Gets …`; get/set ⇒ `Gets or sets …`; get/init ⇒ `Gets or initializes …`. Boolean properties use `… a value indicating whether …`.
  - Constructors: `Initializes a new instance of the <see cref="…"/> class` (or `structure`/`record`).
  - Overrides and interface implementations use `<inheritdoc/>`. Extra information goes in `<remarks>` next to it, never in a replacement `<summary>`.

### 3. Generator model hygiene

A generator test checks that every incremental pipeline model type is equatable and holds no `ISymbol`, `SyntaxNode`, `SyntaxTree`, `Compilation`, `SemanticModel` or `Location` — so caching (ADR 0019) can't be broken silently.

### 4. Property-based and differential testing (CsCheck)

- **Generator fuzzing:** random validator declarations (namespaces, nesting, container kinds, generics, accessibility) must produce code that compiles, with no generator exceptions.
- **Differential testing** (when rules exist): a small reference interpreter of the rule model, living only in the test project, must agree with generated validators on random inputs.
- Iteration counts come from CsCheck's environment variables; CI runs a longer pass nightly.

### 5. Review through artifacts

The GitHub Actions workflow publishes, per PR: generated-code snapshot diffs, the public API diff, the AOT binary size, and (on demand or nightly) benchmark timings and allocations. Reviewers look at these rather than reading generated code by hand.

### 6. Minimal prose

`AGENTS.md` lists the commands to build, test, accept snapshots and run benchmarks, plus one rule: corrections become checks. `CLAUDE.md` imports it.

## Alternatives considered

- **Formal verification (TLA+, Lean).** The only candidate is the parallel async execution semantics (ADR 0018). An exhaustive interleaving test gives most of the value for far less cost; revisit when async is built.
- **State charts and release fuzzing of a running app.** UI-specific. The library equivalent is the nightly long fuzz/differential run.
- **Guidance in AGENTS.md instead of checks.** Unenforceable and goes stale.

## Consequences

- Some legitimate code needs an explicit, reviewed allow-list entry instead of a local suppression.
- Temporary scaffolding methods (`SealForTest`, `SealForSample`) were removed so they can't be copied as house style.
