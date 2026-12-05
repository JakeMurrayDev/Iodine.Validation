# 0002. Custom checks: method groups and inlined lambdas, no delegates

- Status: Accepted
- Date: 2026-12-05

## Context

Users always need custom logic. Under ADR 0001, a lambda inside `Rules` is never executed as a lambda — the generator must decide what to emit for it.

## Decision

Support two forms of `Must(...)` (property-level and object-level):

```csharp
r.RuleFor(x => x.Sku).Must(IsValidSku);         // method group → IsValidSku(instance.Sku)
r.RuleFor(x => x.Qty).Must(q => q % 2 == 0);    // lambda → body inlined: (instance.Qty % 2 == 0)
r.Must(x => x.Start < x.End);                   // object-level
```

- **Method groups** must reference a static method or an instance method on the validator with a matching signature; emitted as a direct call.
- **Lambdas** are inlined with the parameter rewritten. They may reference only their parameter, constants, and members of the validator class. Capturing a local from `Rules` is a compile error (the local never has a value).
- **No `Func<>` is ever allocated or invoked.**

## Alternatives considered

- Method groups only — simpler generator (no syntax rewriting), but clunky for one-liners.

## Consequences

- The generator needs a robust lambda-body rewriter (parameter renaming, `this`-member access).
- An analyzer enforces the capture restriction.
- The same mechanism is reused by conditions (ADR 0010) and async checks (ADR 0018).
