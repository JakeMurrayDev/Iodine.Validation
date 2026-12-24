# AGENTS.md

Iodine.Validation: source-generated, NativeAOT-compatible, allocation-free-on-success validation. Design: [docs/CONTEXT.md](docs/CONTEXT.md) and [docs/adr/](docs/adr/README.md).

## Commands

| Task | Command |
|---|---|
| Build | `dotnet build` |
| Test (all, including policy checks) | `dotnet test` |
| Accept changed generator snapshots, then review the git diff | `IODINE_ACCEPT_SNAPSHOTS=1 dotnet test --project tests/Iodine.Validation.Generator.Tests` |
| Reproduce a fuzz failure | `CsCheck_Seed=<seed> dotnet test --project tests/Iodine.Validation.Generator.Tests` |
| Longer fuzz run | `CsCheck_Iter=5000 dotnet test --project tests/Iodine.Validation.Generator.Tests` |
| NativeAOT check | `dotnet publish tests/Iodine.Validation.AotSample -c Release` |
| Benchmarks | `dotnet run -c Release --project benchmarks/Iodine.Validation.Benchmarks -- --filter '*'` |

## The one rule

When something goes wrong, add an analyzer rule, a banned API, or a test that would have caught it (ADR 0023). Don't add guidance to this file.
