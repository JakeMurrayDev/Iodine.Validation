# 0006. Explicit composition, auto-resolved children, one shared error collector

- Status: Accepted
- Date: 2026-12-05

## Decision

```csharp
r.RuleFor(x => x.ShippingAddress).NotNull().SetValidator<AddressValidator>();
r.RuleForEach(x => x.Lines).SetValidator<OrderLineValidator>();
r.RuleForEach(x => x.Tags).NotEmpty().MaximumLength(30);
```

1. **Explicit composition** — a member is never validated merely because a validator exists for its type.
2. **Child resolution** — dependency-free child ⇒ `ChildValidator.Instance`; child with dependencies ⇒ the parent must take it as a constructor parameter, located by type; missing ⇒ compile error stating what to add.
3. **One collector** — each validator gets an internal `ValidateInto(in T, ref ErrorCollector, string? pathPrefix)`. The whole graph produces exactly one result. Path prefixes are concatenated only on failure.
4. **Allocation-free iteration** — arrays and `List<T>` via spans (`CollectionsMarshal.AsSpan`); struct enumerators when available; plain `IEnumerable<T>` falls back to `foreach`; protobuf collections by index (ADR 0021).
5. **Null children** are skipped by `SetValidator`; add `NotNull()` to require presence.
6. **Recursive types** are allowed (they're just method calls); no built-in depth limit.

## Alternatives considered

- **Implicit validation** of any member whose type has a `[Validator]` — less typing, but surprising and hard to diagnose with DI-dependent children.

## Consequences

- Async-ness and rule sets propagate through this composition (ADR 0011, 0018).
