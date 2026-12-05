# 0011. Compile-time Include and typed rule sets

- Status: Accepted
- Date: 2026-12-05

## Decision

```csharp
r.Include<AuditableValidator>();                       // AuditableValidator : Validator<IAuditable>
r.RuleSet(Sets.Create, r => r.RuleFor(x => x.Id).Empty());
r.RuleSet(Sets.Update, r => r.RuleFor(x => x.Id).NotEmpty());

// generated
[Flags] public enum Sets { Default = 1, Create = 2, Update = 4 }
public ValidationResult Validate(in Customer x, Sets sets = Sets.Default);
```

- **Include** composes another validator's rules for `T` or a base type/interface of `T`. Dependency-free ⇒ rules **inlined** (no call). With dependencies ⇒ resolved like children (ADR 0006). Include cycles are a compile error.
- **Rule sets** are typed `[Flags]`; the generator collects set names from `Rules` and emits the enum. Each block is `if ((sets & Sets.X) != 0)`. Rules outside any set are `Default`.
- Nested and included validators receive sets **by name**; a child lacking a set runs its `Default` rules.

## Alternatives considered

- No rule sets; separate validators sharing an `Include` — simplest, but doubles validator classes and registrations for a common need.
- String-named rule sets (FluentValidation) — typos silently skip rules.
