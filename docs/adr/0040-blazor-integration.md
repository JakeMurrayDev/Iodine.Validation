# 0040. Blazor integration and path resolution

- Status: Accepted
- Date: 2026-12-11

## Context

DEFERRED.md planned `Iodine.Validation.Blazor`: a component that wires a validator into a form and shows each issue next to its control. Blazor finds a control's messages by `FieldIdentifier(owner, member)`, but an issue carries a path (`Lines[2].Sku`), in whichever `PathNaming` the validator uses. Iodine.Headless.Blazor's `Form` has no `EditContext`; its ADR 19 (1.0.0-rc.1) adds a public `IFormValidationHost` / `IFormValidator` hook that pulls a verdict and matches messages by `FieldIdentifier` too.

Recording the owner on `ValidationError` was rejected: the collector caches single-issue results per rule and builds flat validators' errors from static templates (`GetOrCreateSingleInvalid`, `FromBitmask`), and a per-instance owner would break both and allocate on every failure.

## Decision

1. **Path resolution is generated.** Every generated validator implements `IValidationPathResolver<T>`: `TryResolvePath(in T instance, ReadOnlySpan<char> path, out object? owner, out string? member)`. The walk mirrors how paths are built: a chain's path gives its owner expression and source member name (recorded by the parser, so `x.Priority.Value` is `Priority` and camelCase or JSON names map back to members; a `WithPath` path (ADR 0039) maps to the selected member, so `RuleFor(x => x.Email.Value).WithPath("Email")` resolves `Email` to `Value` on `x.Email`, the field a `@bind-Value="model.Email.Value"` control reports); a nested validator's prefix, an index or a key descends into the child's resolver; includes and cases delegate. Conditions and rule sets are ignored. The walk covers the same rule nodes as the `Paths` constants (ADR 0039) but is emitted on its own, because it also needs what `Paths` leaves out: the root, includes and cases under `RuleForEach`. An issue on a collection element resolves to the collection's member; the root path resolves to the instance with an empty member. Computed values don't resolve. The code runs only after validation failed, uses no reflection, and is trimmed away when nothing calls the interface. A form resolves every issue on every change, so lookups in lists, arrays and string-keyed dictionaries don't allocate, and a string key is found by hash rather than by formatting every key (`PathResolutionTests`). Helpers live in `ValidationPathResolution` (hidden from IntelliSense, like `ErrorCollector`).
2. **One component, `Validator<TModel>`**, in a separate package (`net10.0;net11.0`, AOT-compatible) that references `Microsoft.AspNetCore.Components.Forms`, not the ASP.NET Core framework, so it runs on WebAssembly. The model type is inferred from `Model`; inside an `EditForm` it can come from `TModel` and the form's model instead. It resolves `IAsyncValidator<TModel>` from DI; `Validate` replaces the call (rule sets, custom options); `OnValidated` receives every result, warnings included.
3. **Host order.** A cascaded Headless `IFormValidationHost` first (net11.0 only, as Headless targets net11.0), then a cascaded `EditContext`; neither throws.
4. **`EditContext` host.** Submission: on .NET 11 the component adds an async validator to `EditContext.ValidateAsync()`, so `EditForm` waits for async rules; a synchronous `Validate()` (and .NET 10) starts the validation and shows its messages when it completes. A field change validates the model through `RegisterAsyncFieldValidator` (pending and faulted state on .NET 11), raises messages only on that field and retires messages the validator no longer reports elsewhere. Only `Error` issues become messages; issues that resolve to no member go to `FieldIdentifier(model, "")`, which `ValidationSummary` shows.
5. **Headless `Form` host.** The component registers an `IFormValidator`; every pass validates the whole model and returns a complete result. Errors and warnings map to `MessageSeverity` (`Info` becomes `Warning`, as Headless has two severities); unresolved issues are form messages for `FormErrorSummary`.
6. **Headless is pinned** to the exact release candidate (`[1.0.0-rc.1]`) until its 1.0. *Amended 2026-12-24: the pin moved to `[1.0.0-rc.2]`.*

## Alternatives considered

- **Owner and member on `ValidationError`** (option A) — breaks the cached single-issue and bitmask fast paths and allocates on failure; see Context.
- **Reflection over paths** — not trim- or AOT-safe and can't map camelCase or JSON names back to members.
- **Resolver emitted only when the Blazor package is referenced** — validators usually live in a shared model library that doesn't reference Blazor, so the client would get none.
- **A non-generic `<Validator/>` resolving the validator by `Model.GetType()`** — needs `MakeGenericType` or a type registry the generated `AddIodineValidators()` of a shared library wouldn't fill.
- **Two components** (`EditForm` and Headless) — two names for one job; the host is detected.

## Consequences

- `IValidationPathResolver<T>` and `ValidationPathResolution` join the core's public API; every validator snapshot gains the resolver.
- The component is named `Validator`, like the core's base class. In Razor markup there is no conflict (tags match components only); a C# file that imports both `Iodine.Validation` and `Iodine.Validation.Blazor` must qualify one, and code in a namespace under `Iodine.Validation.Blazor` sees the component first.
- Rows must be reference types, as `FieldIdentifier` requires; issues on struct rows go to the summary.
- On every keystroke in `OnChange` mode the whole model is validated; Iodine allocates only on failure.
