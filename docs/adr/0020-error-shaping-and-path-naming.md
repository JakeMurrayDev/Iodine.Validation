# 0020. Error shaping, path naming, attempted values

- Status: Accepted (amended by ADR 0038 for lookups by path; extended by ADR 0039 for generated path constants and `WithPath`)
- Date: 2026-12-05

## Decision

### Shaping (all lazy)
```csharp
result.Errors                                  // ReadOnlySpan<ValidationError>
result.ToDictionary(formatter?, culture?)      // Dictionary<string, string[]> — ValidationProblemDetails.Errors shape
result.ForPath("Lines[2].Sku")                 // errors at an exact path
result.ForPathPrefix("Lines[2]")               // errors under a subtree
result.ToTree()                                // ErrorNode { Name, Errors, Children } built from the flat list
result.ToProblem()                             // Iodine.Validation.AspNetCore; Errors only by default
```
Warnings/Info are included (with severity) in every shape except `ToProblem()`'s default.

### Path format
`Address.City`, `Lines[2].Sku`, `Settings["key"]`; root = empty string. Matches Microsoft.Extensions.Validation and MVC ModelState conventions (Blazor `EditContext`/MVC mapping works directly).

### Path naming (resolved to literals at compile time)
`[Validator(PathNaming = ...)]` or an assembly-level default:
- `Member` (default) — C# member names.
- `CamelCase`.
- `Json` — `[JsonPropertyName]` when present, otherwise the configured naming policy (camelCase default; `[Validator(JsonNamingPolicy = ...)]`). When a `JsonSerializerContext` is supplied, the generator reads its `[JsonSourceGenerationOptions(PropertyNamingPolicy = ...)]` so paths match the serializer exactly.
- `Proto` / `ProtoJson` — protobuf field names / proto JSON names (ADR 0021).

### Attempted values (opt-in, v1)
`.IncludeValue()` per chain or `[Validator(IncludeValues = true)]`. Captured **only on failure**: references stored as-is, value types boxed on failure only. Exposed as `ValidationError.AttemptedValue` and `{PropertyValue}`.

## Alternatives considered

- `[JsonPropertyName]` paths by default — surprising outside APIs; couples the core to JSON naming.
- No tree in v1 — rejected: nothing data-related is deferred.
