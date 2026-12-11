# 0012. Dependency-free core; integrations lit up by references

- Status: Accepted
- Date: 2026-12-05

## Decision

| Package | Contents |
|---|---|
| `Iodine.Validation` | Runtime types + bundled generator/analyzers/code fixes. **No package dependencies.** |
| `Iodine.Validation.AspNetCore` | `IValidatableInfoResolver` adapter for Microsoft.Extensions.Validation (Minimal APIs + Blazor); endpoint filter `.Validate<T>()`; `ToProblem()` returning `ValidationProblem` (400 default, 422 configurable). |
| `Iodine.Validation.Testing` | Test assertions (ADR 0022). |
| later: `Iodine.Validation.Mvc` | `IModelValidatorProvider` for MVC/Razor Pages. |
| later: `Iodine.Validation.Grpc` | See ADR 0021, 0035. |
| later: `Iodine.Validation.Blazor` | `<Validator>` for `EditForm` and Iodine.Headless.Blazor's `Form`. See ADR 0040. |

The generator inspects compilation references:
- `Microsoft.Extensions.DependencyInjection.Abstractions` ⇒ emit `AddIodineValidators()`.
- `Microsoft.Extensions.Options` ⇒ for `[Validator(ForOptions = true)]`, emit `IValidateOptions<T>` (works with `ValidateOnStart`).
- `Google.Protobuf` ⇒ protobuf-aware lowering (ADR 0021).
- `System.Text.Json` attributes ⇒ JSON path naming (ADR 0020).

**No silent no-ops** (an M.E.V pitfall): the ASP.NET adapter falls through to the next resolver for types without an Iodine validator, and an analyzer warns on `.Validate<T>()` for types with no validator.

## Alternatives considered

- One package per integration (FluentValidation style) — more packages to version, most holding a few generated lines.
