# 0044. Bounded verification of generated validators

- Status: Accepted
- Date: 2026-12-17
- Revisits ADR 0023 after the implementation of ADR 0027

## Context

A rule may finish before an earlier rule whose result decides whether the parallel scope stops. A join that discards all cancellation exceptions after a stop can hide an independent cancellation. Even the linked token may already have been canceled by the caller.

## Decision

Run `tests/Iodine.Validation.Verification` with the solution tests on both runtime targets. Keep the model and fixtures local to this test project. No verifier code or dependency ships in a package.

The model enumerates legal completion sequences before replaying them against source-generated validators. Controlled rules complete inline, so the test can compare the started rules, consumption of each rule result, cancellation state and scope completion after every step. The expected issues and first exception follow declaration order. Each failure includes the model parameters and ordered completions.

- A three-chain fail-fast scope has an Error, a Warning and an Error in that order. Each rule can pass, fail, fault or cancel independently. After a stop, a pending rule can also respond to the linked token.
- A degree-two collection covers lengths zero through four, including reuse of both buffer slots. Only elements inside the current window can complete.
- A separate trace cancels the caller token before the join sees its first error. The join suppresses cancellation only for its own token when the token was still active at the stop decision.
- A seven-rule validator covers every pass/fail assignment for synchronous gating, warning severity, both cascade modes and a chain-local `EvenIfInvalid` override.

Run `dotnet test --project tests/Iodine.Validation.Verification -c Release` to replay the complete bounded suite.

## Consequences

The checks cover the listed fixtures and event boundaries. They cannot establish correctness for arbitrary validators, thread schedules or collection sizes. In particular, a caller cancellation racing the stop decision and the call to `Cancel()` shares the same linked token. The model treats the stop decision as one step. Existing differential, allocation and NativeAOT checks remain independent.
