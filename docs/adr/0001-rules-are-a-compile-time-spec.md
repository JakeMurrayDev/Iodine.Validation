# 0001. Rules are a compile-time specification that never runs

- Status: Accepted
- Date: 2026-12-05

## Context

FluentValidation builds rule trees at runtime from expression trees and delegates. That costs startup time, per-call delegate invocations and allocations, and is hostile to NativeAOT and trimming. A source generator can't execute user code; it can only read syntax and symbols.

## Decision

Users declare rules fluently inside a `static void Rules(RuleSet<T> r)` method on a `[Validator]` class:

```csharp
[Validator]
public sealed partial class CreateUserValidator : Validator<CreateUser>
{
    static void Rules(RuleSet<CreateUser> r)
    {
        r.RuleFor(x => x.Email).NotEmpty().EmailAddress();
        r.RuleFor(x => x.Age).InclusiveBetween(18, 120);
    }
}
```

The generator reads the syntax tree of `Rules` and emits straight-line validation code. **`Rules` is never invoked at runtime**; the builder API exists only for IntelliSense and type-checking.

## Alternatives considered

- **Attributes on the model** (DataAnnotations / `[OptionsValidator]` / ZeroAlloc.Validation style) — easy to generate, but not fluent, couples validation into DTOs, awkward for cross-property rules. (Attribute *input* is still supported via ADR 0013.)
- **Runtime fluent API building delegates** — AOT-safe if expression-free, but per-rule delegate calls and build-time allocations; not source-generated.

## Consequences

- Generated code is equivalent to hand-written code: direct member access, no reflection, no delegates.
- Only statically analysable constructs are allowed; the contract is formalised in ADR 0016.
- Follows the `[LoggerMessage]` / `[GeneratedRegex]` "declare intent, generate the fast path" pattern.
