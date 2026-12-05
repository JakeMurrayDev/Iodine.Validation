# 0005. Sealed instance validators with compile-time DI registration

- Status: Accepted
- Date: 2026-12-05

## Context

Custom checks and async rules often need services (catalogs, repositories). Static-only validators can't take dependencies. Assembly scanning for DI registration (FluentValidation) is reflection-based and hostile to trimming/AOT.

## Decision

- Validators are `sealed partial` classes deriving from `Validator<T>` and may use constructor injection (including primary constructors).
- Generated validation methods are non-virtual instance methods — call cost equals a static call. `IValidator<T>` / `IAsyncValidator<T>` exist for DI consumers.
- When `Microsoft.Extensions.DependencyInjection.Abstractions` is referenced, the generator emits `services.AddIodineValidators()` — a plain list of `TryAdd` calls. **No assembly scanning.** Default lifetime singleton; override with `[Validator(Lifetime = ServiceLifetime.Scoped)]`.
- Validators without constructor dependencies get a generated `public static XValidator Instance`.

## Alternatives considered

- **Static-only** — fastest in theory, but no dependencies, blocking async/service-backed rules.
- **Static by default, instance when needed** — two calling conventions, no measurable gain.

## Consequences

- Child validator resolution (ADR 0006) builds on `Instance` vs constructor parameters.
- Validators must be stateless apart from injected dependencies to be safe as singletons (documented).
