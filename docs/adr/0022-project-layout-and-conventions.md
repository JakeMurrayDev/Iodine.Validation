# 0022. Project layout, targets, licensing, versioning

- Status: Accepted
- Date: 2026-12-05

## Decision

- **Targets** — runtime `net10.0;net11.0` (.NET 8 support ended 2026-11-10); generator/analyzers `netstandard2.0`, packed into the runtime nupkg under `analyzers/dotnet/cs`.
- **Namespace** — root `Iodine.Validation`. Generated code lives in the validator's namespace; generated helpers are `file`-scoped.
- **Layout**
  ```
  src/Iodine.Validation/              runtime
  src/Iodine.Validation.Generator/    generator + analyzers + code fixes
  src/Iodine.Validation.AspNetCore/
  src/Iodine.Validation.Testing/
  tests/                              unit, generator snapshot (in-repo helper), allocation, AOT sample
  benchmarks/
  docs/                               CONTEXT.md, adr/, diagnostics/IODINE####.md, DEFERRED.md
  ```
- **Build** — Central Package Management, `TreatWarningsAsErrors`, nullable enabled, deterministic builds, SourceLink.
- **License** — MIT.
- **Versioning** — SemVer; `0.x` until async ships (ADR 0003), then `1.0`. Public API tracked with `PublicAPI.Shipped.txt`/`PublicAPI.Unshipped.txt` analyzers.
- **Testing package (v1)** — `Iodine.Validation.Testing`: framework-neutral assertions (`result.ShouldHaveError("Email", "NotEmpty")`, `ShouldNotHaveErrors()`) usable from xUnit, NUnit, MSTest, TUnit.
