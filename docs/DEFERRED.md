# Deferred and out-of-scope

Policy: **nothing data-related is deferred** — all data shapes (result, errors, paths, attempted values, tree, JSON/proto naming) are in v1.

## Before 1.0 (not deferred past release)

None. Async validation (ADR 0018), the last item, shipped with ADR 0027 and the async wiring in the ASP.NET Core and Testing packages.

## After v1

| Item | Notes |
|---|---|
| `Iodine.Validation.Blazor` | `<IodineValidator/>` component: `EditContext` wiring, generated reflection-free path → `FieldIdentifier` resolver (trim-safe for WASM), rule-set parameter, explicit `ValidateAsync()` for async validators, warnings exposed separately. Separate package because WASM can't reference the ASP.NET Core framework. Until then, Blazor is served by `<DataAnnotationsValidator/>` via the M.E.V adapter (ADR 0012); async rules run through `EditContext.ValidateAsync()`. |
| Per-call validation context | garde-style typed `context(T)` passed to `Validate` for per-request data (tenant settings, etc.). Only if a real need appears; DI (scoped validators, ADR 0025) covers it today. Additive if added: a new `Validator<T, TContext>` base and `IValidator<T, TContext>` beside the existing ones, so nothing needs deciding before 1.0. |
| Runtime `ValidationOptions` parameter | Parked. Optional runtime overrides of compile-time modes (ADR 0008). Only if a real need appears; additive as an extra overload. |

## Out of scope

| Item | Reason |
|---|---|
| protovalidate / rules declared in `.proto` (CEL) | Conflicts with C# `Rules` as single source of truth; CEL evaluation isn't zero-allocation. ADR 0021. |
| Runtime bridging of custom `ValidationAttribute` / `IValidatableObject` | Reintroduces reflection and allocations. ADR 0013. |
| Go-style `RequiredIf` rule family | Covered by `When(...).NotEmpty()`. ADR 0010. |
| String-named rule sets | Replaced by typed `[Flags]` sets. ADR 0011. |
| Implicit (auto) child validation | Composition is explicit. ADR 0006. |
| `Iodine.Validation.Mvc` (`IModelValidatorProvider` for MVC/Razor Pages) | No plan. Minimal APIs (ADR 0031), Blazor and gRPC (ADR 0035) are the supported hosts; MVC actions can call validators and `ToProblem()` directly. |
