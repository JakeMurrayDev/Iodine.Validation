# 0003. Sync first; async before release

- Status: Accepted (async design detailed in ADR 0018)
- Date: 2026-12-05

## Context

Async validation (e.g. "is this email already registered?") is common in FluentValidation usage, but brings `Task` overhead and frequently mixes input validation with business rules. The core must be proven fast first, without closing the door on async.

## Decision

- Implement the synchronous pipeline first.
- Async support ships **before the 1.0 release** (the library stays `0.x` until then — ADR 0022).
- The design is additive: async methods are generated **only** for validators that contain async rules; sync-only validators never carry state machines.
- Nothing in the rules spec, result type, or error collector may assume synchronous execution.

## Alternatives considered

- Sync-only forever, async deferred indefinitely — rejected; async is required for release.
- Async from day one with sync-throws-if-async (FluentValidation) — rejected as a runtime trap and premature complexity.

## Consequences

- See ADR 0018 for the concrete async API, execution order, and parallelism.
