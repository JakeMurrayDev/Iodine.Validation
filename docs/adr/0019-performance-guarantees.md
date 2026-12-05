# 0019. Performance guarantees and how they are enforced

- Status: Accepted
- Date: 2026-12-05

## Decision

### Hard guarantees (CI-enforced tests)
- **0 bytes allocated** by `Validate`/`IsValid` on valid input, including nested objects and collections — asserted with `GC.GetAllocatedBytesForCurrentThread()` in unit tests.
- Failure path allocates only `Invalid` + the errors array (+ nested/indexed path strings, + attempted values when opted in) — asserted with exact byte counts on fixed scenarios.
- Runtime is `IsAotCompatible=true`; a NativeAOT sample app is published in CI with **trim/AOT warnings as errors**.

### Performance targets (BenchmarkDotNet)
- Within **1.2× of a hand-written `if` chain** (baseline in every benchmark).
- Compared against FluentValidation 12.x, ZeroAlloc.Validation, and DataAnnotations via Microsoft.Extensions.Validation.
- Scenarios: flat valid, flat invalid, nested + collections, `IsValid`, async-completing-synchronously.
- **Absolute numbers and allocations** published in the README with reproducible scripts (competitors mostly publish ratios).
- Regression gate: >10% slowdown vs stored baseline on a dedicated run fails CI.

### Generator performance
- Incremental generator using `ForAttributeWithMetadataName`; equatable record pipeline models; no `ISymbol`/`SyntaxNode` held across stages.
- Tests assert cached steps (`IncrementalStepRunReason.Cached`).
- Snapshot tests for all generated output, using a small in-repo helper (`tests/Iodine.Validation.Generator.Tests/Snapshot.cs`): committed `Snapshots/*.verified.cs`, mismatches written to git-ignored `*.received.cs`, accepted by re-running with `IODINE_ACCEPT_SNAPSHOTS=1` and reviewing the git diff. (Verify was dropped on 2026-12-06: its newer versions fail the build without a sponsorship/licensing declaration, and the project needs no third-party test dependency for this.)

## Alternatives considered

- Benchmarks only, no allocation assertions — zero-alloc is the headline promise and would regress silently.
