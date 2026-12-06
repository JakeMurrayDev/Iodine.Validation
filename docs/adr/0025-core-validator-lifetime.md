# 0025. A core ValidatorLifetime enumeration for DI registration

- Status: Accepted
- Date: 2026-12-06
- Supersedes: ADR 0005, as to `[Validator(Lifetime = ServiceLifetime.Scoped)]`

## Context

ADR 0005 shows the lifetime as `[Validator(Lifetime = ServiceLifetime.Scoped)]`. `ServiceLifetime` is defined in `Microsoft.Extensions.DependencyInjection.Abstractions`, and ADR 0012 keeps the core package free of dependencies. An attribute in the core can't take a type from a package the core doesn't reference.

## Decision

- The core defines `ValidatorLifetime` with `Singleton`, `Scoped` and `Transient`, and `[Validator(Lifetime = ValidatorLifetime.Scoped)]` sets it. The default stays `Singleton`.
- The generated `AddIodineValidators()` maps each value to `TryAddSingleton`, `TryAddScoped` or `TryAddTransient`. It is still emitted only when the DI abstractions are referenced.

Every other part of ADR 0005 stands.

## Alternatives considered

- **Take `ServiceLifetime` from the DI abstractions** — the core would depend on them, against ADR 0012.
- **Take an `int`, or read the lifetime from a separate attribute in the integration package** — weaker typing, or a second attribute to learn.

## Consequences

- The enumeration's values match `ServiceLifetime`'s, so the mapping is trivial. It doesn't depend on the numbers.
