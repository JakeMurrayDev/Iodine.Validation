# 0038. Allocation-free lookups by path

- Status: Accepted
- Date: 2026-12-11
- Amends: ADR 0020 (shaping)

## Context

`ForPath` and `ForPathPrefix` (ADR 0020) return arrays, which suits APIs that serialize a field's errors but not a form that asks "does this field have an error, and what is the first message?" for every field on every render. Those questions should cost a scan of the issues and nothing else.

## Decision

`ValidationResult`, and `ValidationResult<T>` by forwarding to its result, gain three methods that take an exact path (ordinal comparison):

```csharp
bool TryGetFirst(string path, out ValidationError error);  // the first issue at the path, in report order
bool HasErrors(string path);                               // whether any issue is at the path
PathErrorEnumerator ErrorsFor(string path);                // foreach (ref readonly ValidationError e in result.ErrorsFor(path))
```

- `PathErrorEnumerator` is a `ref struct` over the issues span that skips other paths; `foreach` over it allocates nothing.
- **Every severity counts**: errors, warnings and info. That matches `Errors`, `ForPath`, `ToDictionary` and `ToTree`, which all list every issue with its severity, so a path that `ForPath` returns issues for is one `HasErrors` reports. A caller that wants only blocking errors checks `error.Severity`. `HasErrors` is named after `Errors`, the span it searches, not after `Severity.Error`.
- A `null` path throws `ArgumentNullException`; the root path is the empty string.
- `ForPath` and `ForPathPrefix` are unchanged.
- All three allocate 0 B, asserted by tests.

## Alternatives considered

- **Only `Severity.Error`**: what a submit button needs, but then `HasErrors(p)` and `ForPath(p).Length > 0` disagree, and showing warnings next to a field would need a second API.
- **A severity parameter**: more overloads for a filter the caller can write in one line.
- **An index built on first lookup** (path → issues): faster for very large results, but it allocates on the result, and results are usually small.

## Consequences

- New public API: `ValidationResult.TryGetFirst`, `HasErrors`, `ErrorsFor`; the same on `ValidationResult<T>`; `PathErrorEnumerator`.
- Each lookup is a linear scan; combined with generated path constants (ADR 0039) a form can show a field's first message without allocating.
