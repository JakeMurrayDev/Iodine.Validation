# 0031. ASP.NET Core integration

- Status: Accepted (refines ADR 0012 and 0020)
- Date: 2026-12-06

## Context

ADR 0012 puts an `IValidatableInfoResolver` adapter, a `.Validate<T>()` endpoint filter and `ToProblem()` in `Iodine.Validation.AspNetCore`. Building it showed facts ADR 0012 didn't record:

- Microsoft.Extensions.Validation (M.E.V) changed shape between releases. On .NET 10 it is `[Experimental("ASP0029")]` and exposes only `IValidatableInfo.ValidateAsync`; on .NET 11 it is stable, with `IValidatableTypeInfo`/`IValidatableParameterInfo` (sync `Validate` and `ValidateAsync`) and `ValidateContext.AddValidationError`.
- Minimal APIs consult the resolvers for every endpoint parameter even without `AddValidation()`, but the resolver that turns a parameter into something validatable is generated into the application by M.E.V's own generator when it sees `AddValidation()`.
- M.E.V's endpoint filter always answers 400 and has no notion of severity.
- `TypedResults.ValidationProblem` is fixed at status 400.
- With reflection-based JSON disabled (NativeAOT), `HttpValidationProblemDetails` and `ProblemDetails` have no serialization metadata unless the application adds it.
- Blazor's `DataAnnotationsValidator` (`EnableDataAnnotationsValidation`) routes whole-model validation through M.E.V on .NET 11 and maps each error to a field by `ValidationError.Container` and `Name`.

## Decision

1. **M.E.V adapter on .NET 11 only.** The package targets `net10.0;net11.0`; the adapter compiles only for .NET 11. Using the .NET 10 preview API would need a suppression of ASP0029, which ADR 0023 forbids. On .NET 10, `.Validate<T>()` and `ToProblem()` are the integration.
2. **Generated registration lights it up.** When a compilation references `Iodine.Validation.AspNetCore`, the generated `AddIodineValidators()` also calls `AddIodineValidatable<TModel>()` for each validator, which registers the model with the adapter (deduplicated). `AddIodineValidatable<T>()` is public so hand-written `IValidator<T>` implementations can opt in. No reflection or `MakeGenericType`: each closed generic is instantiated by generated code.
3. **Resolver first, answering for types and parameters.** A post-configure step inserts one resolver at index 0 of `ValidationOptions.Resolvers`, whatever order `AddValidation()` and `AddIodineValidators()` are called in. It answers `TryGetValidatableTypeInfo` and `TryGetValidatableParameterInfo` only for registered models (unwrapping `Nullable<T>`), so `AddValidation()` is optional for Iodine types and every other type falls through to the next resolver (ADR 0012).
4. **Mapping.** `IValidator<T>` is resolved from `ValidateContext.ServiceProvider` (the request scope), so every lifetime works. Only `Error` issues become M.E.V errors (ADR 0009); warnings and info never fail a request. `Path` is the Iodine path (ADR 0020) prefixed with `CurrentValidationPath`; `Name` is the path relative to the model and `Container` the model, so Blazor shows top-level member errors next to their fields and nested ones in the summary. `TryFindProperty` answers no, so Blazor's per-field validation doesn't re-run Iodine rules between submits. A missing validator throws instead of passing silently.
5. **`.Validate<T>()` takes over the endpoint.** It validates every argument of type `T`, answers with `IodineValidationOptions.StatusCode` (400 default, 422 configurable) and optionally warnings, advertises that response in endpoint metadata, and disables M.E.V for that endpoint so the configured response is the one sent. An endpoint with no parameter of type `T` throws on its first request; IODINE0180 warns at compile time when `T` has no validator.
6. **Problem shapes.** `ToProblem()` returns `ValidationProblem` (always 400, typed for `Results<...>`); `ToProblemDetails(statusCode)` builds `HttpValidationProblemDetails` for any status. `errors` holds Errors only; with `includeWarnings` the `warnings` and `info` extensions hold the other severities in the same path-keyed shape.
7. **Localization.** Messages use the `IValidationMessageFormatter` registered in DI, if any, and `IodineValidationOptions.Culture`, defaulting to the request's `CurrentUICulture` (not the invariant culture the core defaults to).
8. **AOT JSON.** `AddIodineValidation()` appends a source-generated context for `ProblemDetails`, `HttpValidationProblemDetails` and `Dictionary<string, string[]>` to the HTTP JSON options, after the application's resolvers. A separate NativeAOT minimal API sample (`tests/Iodine.Validation.AspNetCore.AotSample`) is published in CI; the core AOT sample stays free of ASP.NET Core.
9. **Async seam.** The adapter's `ValidateAsync` runs the sync validator today. When ADR 0018 lands, it resolves `IAsyncValidator<T>` and awaits it; the sync `Validate` (used by older Blazor paths) keeps calling `IValidator<T>`, which async-only validators don't implement, so that path fails loudly rather than blocking.

## Alternatives considered

- Requiring `AddValidation()` — a silent no-op when forgotten.
- Calling `AddProblemDetails()` from `AddIodineValidation()` — also changes exception handling and status-code pages application-wide.
- Leaving M.E.V on for `.Validate<T>()` endpoints — it answers first with a fixed 400, so the configured status code would never be seen.
- An open-generic resolver built with `MakeGenericType` — not NativeAOT-safe.

## Consequences

- Minimal API apps on .NET 11 validate Iodine types with `AddIodineValidators()` alone; .NET 10 apps use `.Validate<T>()`.
- Data annotations on other parameters of a `.Validate<T>()` endpoint aren't validated.
- A real Blazor field mapping (nested `FieldIdentifier`s, per-field validation) still needs the later `Iodine.Validation.Blazor` package (DEFERRED.md).
