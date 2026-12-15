# 0033. Benchmark comparisons and the regression gate

- Status: Accepted (supersedes the "Regression gate" bullet of [0019](0019-performance-guarantees.md) and makes its comparison list concrete); failing CI on a slowdown superseded by [0041](0041-report-only-benchmark-timing-on-ci.md)
- Date: 2026-12-06

## Context

ADR 0019 asks for comparisons with FluentValidation 12, ZeroAlloc.Validation and DataAnnotations via
Microsoft.Extensions.Validation, absolute numbers in the README, and a CI gate that fails on a ">10% slowdown vs stored
baseline on a dedicated run". Building it turned up three facts the ADR didn't account for:

- **CI has no dedicated machine.** The benchmark job runs on a shared `ubuntu-latest` (x64) runner; the published
  numbers come from a developer machine (Apple Silicon, Arm64). Absolute times from one are meaningless on the other,
  and shared runners vary by more than 10% from run to run on their own.
- **The scenarios are nanosecond-scale.** Iodine's valid flat `Validate` takes about 4 ns, where 10% is 0.4 ns: one or
  two instructions, or a change in code alignment.
- **Means are skewed by outliers** (GC, interrupts, other tenants); medians are not.

## Decision

### Comparisons

The scenario benchmarks (flat valid, flat invalid, nested + collection, `IsValid`) run five implementations of the same
rules side by side, and every `[GlobalSetup]` throws unless all five report the same number of errors:

| Implementation | How it's measured |
|---|---|
| Hand-written `if` chain | The `Baseline = true` row. |
| Iodine.Validation | `Validate`, and `IsValid` in the `IsValid` scenario. |
| FluentValidation 12.1 | `Validate`, `RuleLevelCascadeMode = Stop`. |
| ZeroAlloc.Validation 3.0.1 | Attribute-annotated copies of the models (`Za*`), generated validators, `[StopOnFirstFailure]` where a property has two rules. It has no short-circuiting `IsValid`, so that scenario uses `Validate(...).IsValid`. |
| DataAnnotations via Microsoft.Extensions.Validation 11.0 | Attribute-annotated copies of the models (`Da*`), source-generated `[ValidatableType]` metadata, the synchronous `IValidatableTypeInfo.Validate` added in 11.0, one `ValidateContext` per call as the API requires. `[Required]` short-circuits a property's other attributes, which matches stop-at-first-failure for these models. |

ZeroAlloc.Validation exists on NuGet and expresses all four scenarios, so nothing was left out. Its `[Matches]` compiles
its own `Regex` (`RegexOptions.Compiled`) rather than sharing the `[GeneratedRegex]` the others use, and its
`[NotEmpty]` accepts whitespace-only strings; neither affects these inputs.

The async-completing-synchronously scenario belongs with async validation (ADR 0018) and is added by that work, not here.

### Regression gate

`benchmarks/Iodine.Validation.Benchmarks.Gate` (a small C# console, no dependencies) compares BenchmarkDotNet JSON
reports with `benchmarks/baseline/baseline.json`:

- **Gated benchmarks:** every method whose name starts with `Iodine` in a class that has a hand-written reference
  (`HandWritten`, or `HandWritten_X` for `…_X`). Competitors are measured but not gated.
- **Time:** each benchmark's **median** over the median of its hand-written reference **from the same run**, compared
  with the same ratio in the baseline. Normalizing by the reference cancels machine, OS, runtime and load differences
  to first order, so one baseline serves both a developer machine and CI. It fails when the ratio is more than **10%**
  above the baseline's **and** the excess is at least **0.5 ns** per operation (the noise floor).
- **Reproduce before failing:** a slowdown in one run is only a *suspect* (exit code 3). CI then reruns just the suspects
  and their references and compares both runs; it fails only if every run is slow (2 confirmations by default).
- **Allocations:** bytes per operation are deterministic, so **any** increase fails at once.
- **Missing benchmarks** (in the baseline, absent from the run) fail, so a rename can't silently ungate something; new
  ones are reported and not failed until they are added to the baseline.
- CI runs the gate in the existing benchmark job (nightly, `workflow_dispatch` with `benchmarks`, or a PR labelled
  `benchmarks`) and uploads a `baseline-candidate.json` from every run. To refresh the baseline, commit a candidate (or
  run `gate update` locally) in a PR that says why.

## Alternatives considered

- **Absolute means against a baseline** (the ADR 0019 wording): fails constantly on shared runners and can't compare
  Arm64 with x64.
- **A baseline per environment** (one recorded on CI): stays tied to whatever hardware the hosted runner pool has that
  month, and needs a CI round trip to update. Ratios to the hand-written reference make it unnecessary; if they prove
  too noisy, a CI-recorded baseline is the next step.
- **Statistical tests between runs** (e.g. Mann-Whitney on the raw measurements, as BenchmarkDotNet's `--statisticalTest`
  does): needs both builds in one job and doubles its length; a threshold on medians plus a confirming rerun is simpler
  and catches the regressions that matter here.
- **Ratio to the hand-written row as a hard limit** (fail above 1.2×, ADR 0019's target): checks the design target
  rather than change over time, and on a noisy runner the 1.0–1.1× ratios measured today sit close enough to it to
  flap. Left out; the README reports the ratios.

## Consequences

- The gate's own behaviour is tested in `tests/Iodine.Validation.Benchmarks.Gate.Tests` (the one test project allowed to
  reference a project outside `src/`; the policy test names it explicitly).
- A change that speeds up the hand-written reference but not Iodine (for example a runtime upgrade) shows up as an Iodine
  slowdown; refresh the baseline in that PR.
- The README's absolute numbers are from one machine and are labelled with it; ratios are what transfers.
