# 0043. Awaiting EditForm submissions and ordering field checks

- Status: Accepted
- Date: 2026-12-15
- Supersedes the EditContext submission and field ordering behavior in ADR 0040.

## Context

On .NET 10, EditForm makes its submit decision when synchronous validation returns. An asynchronous rule can report an error after the valid handler has run. A second race affects both targets because a field check can retire messages on other fields.

## Decision

Synchronous validation reports a pending message until the verdict is available. A synchronous verdict replaces it before the submit decision. For asynchronous rules on .NET 10, the submit handler awaits `Validator<TModel>.ValidateEditContextAsync()`, which runs the EditContext validators and waits for this component. On .NET 11 use native async validation.

Only the newest whole-model field check may reconcile messages. It covers all fields changed since the last accepted result. A submission supersedes earlier field checks and revalidates if another edit arrives during the check.

## Alternatives considered

Blocking the renderer on an asynchronous rule can deadlock it. Automatically resubmitting on completion risks running the handler twice and bypassing other validators.

## Consequences

A .NET 10 form with suspending rules must use `OnSubmit` to save on the first valid attempt. Synchronous rules keep working with `OnValidSubmit`. Headless Form retains its existing asynchronous host contract.
