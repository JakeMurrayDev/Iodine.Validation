# Iodine.Validation — Context

Iodine.Validation is a **source-generated, NativeAOT/trim-compatible, allocation-free-on-success** validation library for .NET with a fluent authoring style. It exists because reflection- and expression-tree-based libraries (notably FluentValidation) pay runtime costs that a compile-time generator can eliminate entirely.

The guiding principle: **the user declares intent; the generator emits the code you would have written by hand.**

## Goals

- **Fast** — within 1.2× of a hand-written `if` chain (ADR 0019).
- **Memory efficient** — 0 bytes allocated on the valid path, enforced by tests (ADR 0019).
- **AOT/trim safe** — no reflection, no expression trees, no runtime code generation, no assembly scanning.
- **Fluent** — familiar `RuleFor(x => x.Prop).NotEmpty()` style, without being limited to FluentValidation's feature set.
- **Correct by construction** — misuse is a compile error with a documented diagnostic, never a silent no-op.

## Targets

- Runtime: `net10.0;net11.0` (.NET 8 left support on 2026-11-10).
- Generator/analyzers: `netstandard2.0` (Roslyn requirement), packed into the runtime package.
- .NET 11 lights up C# 15 union support on `ValidationResult` (ADR 0004).

## Architecture overview

```
User code                                  Generator output (same partial class)
─────────────────────────────────────      ─────────────────────────────────────────────
[Validator]                                 ValidationResult Validate(in T, Sets = Default)
sealed partial class XValidator(deps)       bool IsValid(in T)
  : Validator<T>                            bool TryValidate(in T, out Validated<T>, out ValidationResult)
{                                           internal void ValidateInto(in T, ref ErrorCollector, string? prefix)
  static void Rules(RuleSet<T> r) {...}     static readonly RuleDescriptor _rN ...   (one per rule call site)
  bool CustomCheck(...) => ...;             [Flags] enum Sets { Default, ... }
}                                           static Instance (if no ctor deps)
                                            ValidateAsync / IsValidAsync / TryValidateAsync (if async)
                                            + AddIodineValidators() (if M.E.DI referenced)
                                            + IValidateOptions<T> (if ForOptions and M.E.Options referenced)
```

`Rules` is read as syntax by an incremental generator and is **never executed**. Everything inside it lowers to straight-line code: direct member reads, direct static/instance calls, plain `if`/`switch`, span-based loops.

## Glossary

**Validator** — A `sealed partial` class annotated `[Validator]` deriving from `Validator<T>`. Instances support constructor injection. The generator implements its validation methods. (ADR 0005)

**Rules spec** (`Rules` method) — `static void Rules(RuleSet<T> r)`: the compile-time specification of a validator's rules. Never runs; `RuleSet<T>` cannot be instantiated. Its permitted contents are defined by the **Rules contract**. (ADR 0001, 0016)

**Rules contract** — The strict set of syntax allowed inside `Rules`: calls rooted on `r` or a block parameter, member-access selectors, constant/static/selector arguments, capture-free lambdas. Anything else is an `IODINE####` compile error. (ADR 0016)

**Selector** — A lambda of member-access chain shape (`x => x.Address.City`) identifying the value a rule chain validates, or the other side of a cross-property comparison. Intermediate nulls skip the chain. (ADR 0010, 0016)

**Rule chain** — A `RuleFor(selector)` / `RuleForEach(selector)` followed by rules (`.NotEmpty().MaximumLength(100)`). Stops at its first failure by default. (ADR 0008)

**Rule** — A single check. Every rule — built-in or user-defined — is a `[Rule]`-annotated static method whose first parameter is the value; extra parameters are **rule arguments**. (ADR 0017)

**Custom check** — `Must(...)`/`MustAsync(...)` with a method group (emitted as a direct call) or a capture-free lambda (body inlined). No delegates are allocated. (ADR 0002)

**Rule argument** — A parameter of a rule beyond the value: a constant, a static member, or a selector. Named in message templates (`{MaxLength}`). (ADR 0016, 0017)

**Rule descriptor** (`RuleDescriptor`) — A `static readonly` object emitted once per rule call site holding code, display name, localization key, default message template, constant arguments and severity. Errors reference it instead of carrying strings. (ADR 0007)

**Object-level rule** — A rule on the whole instance (`r.Must(x => x.Start < x.End)`). Skipped when a property rule already produced an Error, unless `.EvenIfPropertiesInvalid()`. (ADR 0008)

**Condition** — `When`/`Unless`, placed *before* the rules it guards, on a chain or as a block. Evaluated once. (ADR 0010)

**Cascade** — Stop/continue behaviour. Within a chain: stop (default). Across chains: continue (default). Configured at compile time. (ADR 0008)

**Severity** — `Error`, `Warning`, `Info`. Only `Error` makes a result invalid. `IsValid` doesn't evaluate non-Error rules. (ADR 0009)

**Child validator** — Another validator applied to a member via `SetValidator<TValidator>()`. Resolved from its static `Instance` (no deps) or from a constructor parameter of the parent. (ADR 0006)

**Error collector** (`ErrorCollector`) — The single, lazily-allocated buffer threaded by `ref` through `ValidateInto` calls so a whole object graph produces one result. (ADR 0006)

**Include** — `r.Include<TOtherValidator>()`: compose another validator's rules for `T` (or a base type/interface). Inlined when dependency-free. (ADR 0011)

**Rule set** — A named group of rules declared with `r.RuleSet(Sets.Create, ...)`. The generator emits a `[Flags] enum Sets`; propagated to nested validators by name. Rules outside any set are `Default`. (ADR 0011)

**Case** — `Case<T>(...)`: per-case rules on a C# union (via `TryGetValue` when available) or a class hierarchy (via `is T`). Protobuf `oneof` has an equivalent enum-based form. (ADR 0014, 0021)

**ValidationResult** — `readonly struct`; `null` issues ⇒ zero allocation. On .NET 11 it is a hand-written `[Union]` with cases **Valid** (may carry warnings) and **Invalid** (≥1 Error), with non-boxing `TryGetValue`. Equal when both hold no issues or the same issues instance. `TryGetFirst`, `HasErrors` and `ErrorsFor` look issues of every severity up by exact path without allocating. (ADR 0004, 0009, 0036, 0038)

**ValidationError** — A `readonly struct` of `Path`, `RuleDescriptor`, `Severity`, and optional `AttemptedValue`. Message formatted lazily via `FormatMessage` (cached per descriptor unless it reads an attempted value) or `TryFormatMessage` into a span. (ADR 0007, 0037)

**Path** — Location of an error: `Address.City`, `Lines[2].Sku`, `Settings["key"]`; root is empty. Literal at compile time; only prefixes/indices are concatenated, on failure only. (ADR 0020)

**Path naming** — Compile-time policy for path segments: `Member` (default), `CamelCase`, `Json` (`[JsonPropertyName]` + policy), `Proto`, `ProtoJson`. Not applied to a `WithPath` path. (ADR 0020, 0021, 0039)

**Paths** — The nested `public static class Paths` generated on every validator: a `const string` per statically known path under its path naming (`SignUpValidator.Paths.Email`), plus `XAt(index)`/`XAt(key)` helpers for collection elements. Nested validators keep their own. (ADR 0039)

**WithPath** — `.WithPath("Email")`: a constant path for a chain, used verbatim, typically to report a wrapped value (`x => x.Email.Value`) at the field's path. The display name defaults to its last segment. (ADR 0039)

**Attempted value** — Opt-in (`.IncludeValue()`) capture of the failing value; captured only on failure. (ADR 0020)

**Validated\<T\>** — A `readonly struct` proving `T` passed validation; constructible only by a validator via the protected `Seal`. (ADR 0015)

**Async validator** — A validator containing (directly or transitively) an async rule. Exposes only async APIs. Async-ness is inferred and propagates. (ADR 0018)

**Parallel block** — `r.Parallel(...)` or validator-wide `AsyncExecution.Parallel`: async rules started together and awaited in declaration order. (ADR 0018)

**DataAnnotations lowering** — `r.IncludeDataAnnotations()`: known `System.ComponentModel.DataAnnotations` attributes on `T` compiled to inline rules. (ADR 0013)

**OneOf** — `r.OneOf(x => x.PaymentCase).When(Case, ...).Otherwise(...)`: per-case rules keyed on an enumeration such as a protobuf `oneof` case, with exhaustiveness checking. (ADR 0021, 0030)

**Protobuf lowering** — Generated messages detected by shape: `RepeatedField` iterated by index, `Has*` presence for `NotNull()`, maps validated by key (`labels["gift"]`), proto field names in paths. (ADR 0021, 0030)

**Integration lighting** — The generator emits DI, Options, and protobuf-aware code only when the corresponding assemblies are referenced. (ADR 0012, 0021)

**Async gate** — An async rule runs only while no Error from a synchronous rule has been collected, anywhere in the shared collector; `EvenIfInvalid()` opens it for one chain. (ADR 0027)

## Decision index

See [`adr/README.md`](adr/README.md). Deferred and out-of-scope items: [`DEFERRED.md`](DEFERRED.md).
