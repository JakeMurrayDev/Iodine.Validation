# 0024. Public ValidateInto; composition across assemblies

- Status: Accepted
- Date: 2026-12-06
- Supersedes: ADR 0006, decision 3, as to the accessibility of `ValidateInto`

## Context

ADR 0006 made `ValidateInto(in T, ref ErrorCollector, string? pathPrefix)` internal. A parent validator calls its children's `ValidateInto`, so an internal method limited `SetValidator<T>()` and `Include<T>()` to validators in the same project, and the generator reported IODINE0060 for any other. Validators for shared models often live in a shared library, so the same-project limit forced users to copy them or to give up one shared collector.

## Decision

1. Each generated validator has `public void ValidateInto(in T, ref ErrorCollector, string? pathPrefix, Sets sets = Sets.Default)`. It is marked `[EditorBrowsable(EditorBrowsableState.Never)]` and documented as infrastructure for generated code, like `ErrorCollector`.
2. `SetValidator<T>()` and `Include<T>()` accept a `[Validator]` class from a referenced assembly. The generator reads what it needs from the referenced type's generated members:
   - rule set names from the members of its nested `Sets` enumeration;
   - whether it is dependency-free from its static `Instance` property.
   If either the `Sets` enumeration or a public `ValidateInto` is missing, the type isn't a validator.
3. IODINE0060 remains for type arguments that aren't validators, retitled "Type is not a validator".
4. Include cycles are checked within the project only. A referenced assembly can't include a validator from the project that references it.

Every other part of ADR 0006 stands: one collector for the whole graph, path prefixes applied only on failure.

## Alternatives considered

- **Keep `ValidateInto` internal and use `InternalsVisibleTo`** — every library would need to name its consumers.
- **Compose through `IValidator<T>.Validate`** — each child would produce a separate result, and the results would be merged. This allocates on the valid path, so it breaks ADR 0019.
- **Inline a referenced validator's rules** — rules are read from syntax (ADR 0001), and a referenced assembly has none.

## Consequences

- `ValidateInto` and its parameter order are public API. Changing them is a breaking change for assemblies built with an earlier generator.
- A referenced validator whose `ValidateInto` has a different number of parameters, such as one built by another generator version, is rejected by IODINE0060 rather than failing to compile in generated code.
- Composition across an assembly boundary allocates nothing on success, tested with both a metadata reference and a compilation reference.
