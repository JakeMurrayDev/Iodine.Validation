# Deferred and out-of-scope

Policy: **nothing data-related is deferred** — all data shapes (result, errors, paths, attempted values, tree, JSON/proto naming) are in v1.

## Before 1.0 (not deferred past release)

None. Async validation (ADR 0018), the last item, shipped with ADR 0027 and the async wiring in the ASP.NET Core and Testing packages.

## After v1

| Item | Notes |
|---|---|
| `Iodine.Validation.Mvc` | `IModelValidatorProvider` for MVC/Razor Pages (Microsoft.Extensions.Validation doesn't cover MVC). ADR 0012. |
| `Iodine.Validation.Blazor` | `<IodineValidator/>` component: `EditContext` wiring, generated reflection-free path → `FieldIdentifier` resolver (trim-safe for WASM; built on the generated `Paths` walk, ADR 0039), rule-set parameter, explicit `ValidateAsync()` for async validators, warnings exposed separately. Separate package because WASM can't reference the ASP.NET Core framework. Until then, Blazor is served by `<DataAnnotationsValidator/>` via the M.E.V adapter (ADR 0012); async rules run through `EditContext.ValidateAsync()`. |
| `Iodine.Validation.CSUI` | Adapter that maps a `ValidationResult` by path onto the `Field` and `Form` primitives of Iodine.Headless.CSUI. Those primitives take errors through a small contract of their own and don't depend on this library; the adapter looks fields up with `TryGetFirst`/`ErrorsFor` (ADR 0038) and the generated `Paths` constants (ADR 0039). |
| `Iodine.Validation.Grpc` | `ToBadRequest()`, `ToRpcException()`, server interceptor. ADR 0021. |
| Per-call validation context | garde-style typed `context(T)` passed to `Validate` for per-request data (tenant settings, etc.). Not yet discussed; DI covers most cases today. |
| Runtime `ValidationOptions` parameter | Optional runtime overrides of compile-time modes (ADR 0008). Only if a real need appears. |

## Out of scope

| Item | Reason |
|---|---|
| protovalidate / rules declared in `.proto` (CEL) | Conflicts with C# `Rules` as single source of truth; CEL evaluation isn't zero-allocation. ADR 0021. |
| Runtime bridging of custom `ValidationAttribute` / `IValidatableObject` | Reintroduces reflection and allocations. ADR 0013. |
| Go-style `RequiredIf` rule family | Covered by `When(...).NotEmpty()`. ADR 0010. |
| String-named rule sets | Replaced by typed `[Flags]` sets. ADR 0011. |
| Implicit (auto) child validation | Composition is explicit. ADR 0006. |
