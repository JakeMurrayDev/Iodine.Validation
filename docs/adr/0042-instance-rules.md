# 0042. Instance Rules and injected checks

- Status: Accepted
- Date: 2026-12-15
- Supersedes the static-only restriction in ADRs 0016 and 0027.

## Context

A static `Rules` method cannot refer to an injected service. The generated validator already runs on an instance and the container already controls its lifetime (ADRs 0005 and 0025).

## Decision

Accept either a static or an instance `void Rules(RuleSet<T> r)`. The generator still reads exactly one declaration and never invokes it. Instance predicates can call validator methods or use members and primary constructor parameters in expression lambdas. The generator emits direct calls and inlines predicates as in ADR 0002. This includes conditions and asynchronous checks, with the original cancellation token.

Reusable `[Rule]` methods stay static. Descriptor arguments and static key selectors cannot capture a service. Checks that use database dependencies in parallel retain the IODINE0116 diagnostic.

## Alternatives considered

Resolving services inside each check would couple the core to a container and move dependency lookups into the validation path.

## Consequences

Existing static specifications keep working. A validator with a scoped dependency needs a scoped or shorter lifetime and must be resolved in a scope. The validator has no generated singleton when construction requires arguments. No service is cached in a rule descriptor.
