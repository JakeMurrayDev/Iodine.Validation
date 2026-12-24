# 0041. Benchmark timing is report-only on hosted CI runners

- Status: Accepted
- Date: 2026-12-13
- Supersedes: ADR 0033, as to failing CI on a slowdown

## Context

ADR 0033 gates each Iodine benchmark's median time over its hand-written reference's, on the assumption that the
ratio cancels machine differences "to first order" so that one baseline serves a developer machine and CI. The first
nightly runs disproved it for these nanosecond-scale scenarios. With no change to `src/` between them, the hosted
`ubuntu-latest` pool handed out three different CPUs and the ratios moved with them:

| Runner CPU | `IsValid_Flat` ratio | `FlatInvalid` ratio | Gate |
|---|---|---|---|
| AMD EPYC 9V45 | 1.10–1.21 | under the threshold | pass, once only because the rerun wasn't slow |
| AMD EPYC 9V74 | 1.01 | 1.06–1.08 | fail (`FlatInvalid`) |
| Intel Xeon Platinum 8370C | 1.26 | 1.07 | fail (both) |

The baseline, from an Apple M5 Pro, has 1.046 and 0.861. Each failing benchmark is consistently slow on one CPU and fine
on another: no threshold catches a real 10% slowdown without failing on half the runners, and the confirming rerun
doesn't help because it runs on the same CPU. A baseline recorded on CI, the fallback ADR 0033 names, has the same
problem because the x64 runners disagree with each other.

## Decision

- The gate gets `--timing report-only` (`GateOptions.TimingReportOnly`). A slowdown that would have been a suspect or a
  regression is listed with the verdict **Slower** and doesn't fail or ask for a rerun. New allocations and missing
  benchmarks still fail, since neither depends on the CPU.
- CI runs the gate once, with `--timing report-only`. The rerun-the-suspects step is gone. A policy test in
  `tests/Iodine.Validation.Benchmarks.Gate.Tests` checks that the workflow keeps the flag.
- Timing is gated where the CPU is fixed: run `gate compare` without the flag on the machine the baseline came from (the
  default is `--timing gate`), before merging a change that could affect the hot path.
- The job summary still shows every ratio, so a slowdown on CI is visible in the nightly report.

## Alternatives considered

- **A baseline per CPU model**, selected by the processor name BenchmarkDotNet reports: would gate timing on CI again,
  but needs a baseline for every CPU the pool hands out. Those change without notice, and an unknown one would have to
  fall back to report-only anyway. Worth revisiting if CI gets a fixed (self-hosted or larger) runner.
- **A wider threshold on CI** (say 30%): still flaps on the CPU that is worst for a given benchmark, and a 30% gate
  wouldn't catch the regressions that matter.
- **Dropping the benchmark job from CI**: loses the allocation check, which doesn't depend on the CPU, and the
  nightly numbers.

## Consequences

- A timing regression no longer fails CI. It shows up as **Slower** in the nightly summary, and on the baseline machine
  when the gate is run there.
- The baseline is still recorded on a developer machine. CI's `baseline-candidate.json` remains useful for allocations
  and new benchmarks, but committing it changes the machine that local timing runs are compared with.
