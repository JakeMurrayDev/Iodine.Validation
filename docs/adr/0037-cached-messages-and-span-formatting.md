# 0037. Cached messages and span formatting

- Status: Accepted
- Date: 2026-12-11
- Amends: ADR 0007 (lazy messages)

## Context

ADR 0007 formats messages lazily: nothing is formatted until `FormatMessage` is called. A form, though, calls it on every render for every field with an issue, and each call built the same string again (272 B for a `{PropertyValue}` message through a `StringBuilder`). Validators run on many threads, so any cache has to be safe without locks.

## Decision

1. **One cached message per descriptor.** `RuleDescriptor` keeps the last message formatted from it in a single immutable entry: template, culture, whether the template reads `{PropertyValue}`, and the text. The entry is replaced as a whole with `Volatile.Write`; readers see either the old entry or the new one, never a mix. No lock, no dictionary.
2. **The key is the template and the culture.** The template is whatever the formatter supplied, or the default; it is compared by reference first, then by value. The culture depends on what the message formats:
   - only strings (display name, property name, string arguments): the entry fits **any culture**;
   - a number or another value type: the entry fits **the same culture instance**, and is stored only when that culture is read-only (`CultureInfo.InvariantCulture`, the default here, or one from `GetCultureInfo`), so a later change to a mutable culture's number format can't leave stale text;
   - a reference-type argument other than `string`: **never cached**, since its `ToString` can change.
3. **`{PropertyValue}` is formatted every time** when the error has an attempted value: the value differs per error, while the descriptor is shared. A message from the same template without an attempted value is cached as usual. The uncached path now writes into a stack buffer (falling back to `ArrayPool<char>`) and allocates only the final string.
4. **`TryFormatMessage(Span<char> destination, out int charsWritten, formatter?, culture?)`** writes the same text into a caller's buffer. It copies the cached message when there is one and never fills the cache, so it allocates nothing whenever every value is a string or `ISpanFormattable`, `{PropertyValue}` included. It returns `false` when the destination is too small.
5. Repeated `FormatMessage` calls allocate 0 B after the first, asserted by tests, including under concurrent formatting.

## Alternatives considered

- **A dictionary keyed by (template, culture)** per descriptor or global: covers alternating cultures, but it needs locking or a concurrent dictionary, grows without bound, and costs a lookup on every call. One entry covers the common case of one UI culture; alternating cultures still work, they just format again.
- **Formatting eagerly at validation time**: reverses ADR 0007.
- **Caching only for read-only cultures**: `CultureInfo.CurrentUICulture` isn't read-only, so strings-only messages, the most common kind, would miss for every UI. Tracking what the message actually depends on lets those hit for any culture.

## Consequences

- `ValidationError.FormatMessage` returns the same string instance for repeated calls that hit the cache.
- Each descriptor holds at most one extra string and a small entry object.
- New public API: `ValidationError.TryFormatMessage`.
