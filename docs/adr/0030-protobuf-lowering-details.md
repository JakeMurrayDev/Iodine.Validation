# 0030. Protobuf lowering: maps, presence, oneof and proto names

- Status: Accepted
- Date: 2026-12-06
- Sign-off: the maintainer accepted the per-validation `MapField` enumerator allocation (decision 3) on 2026-12-08.
- Supersedes: ADR 0021, as to iterating `MapField<K,V>` by index; ADR 0019, as to allocation-free iteration of non-empty protobuf maps

## Context

ADR 0021 lists protobuf-aware lowering for v1 but leaves the details open. Building it showed three gaps:

- `MapField<K,V>` has no positional indexer. Its only enumerator, `GetEnumerator()`, returns `IEnumerator<KeyValuePair<K,V>>`, a boxed class that allocates 56 bytes. `Keys` and `Values` also allocate a view. A map can't be iterated by index.
- Protobuf field names live only in the serialized `FileDescriptorProto` that protoc embeds as a base64 string in each `*Reflection` class's static constructor. No attribute carries them, and a metadata reference doesn't expose a method body.
- ADR 0021 shows `.OneOf(x => x.PaymentCase).When(...)` but not how exhaustiveness is checked.

## Decision

1. **Detection.** A message is a class that implements `Google.Protobuf.IMessage<T>`; a field is an instance property with a matching `const int {Name}FieldNumber`. Everything is matched by name, so `Iodine.Validation` keeps no dependency on Google.Protobuf (ADR 0012). Messages aren't reported by IODINE0007: generated messages are always mutable.
2. **Repeated fields.** `RuleForEach` over `RepeatedField<T>` loops over `Count` and the indexer, so it allocates nothing.
3. **Maps.** `RuleForEach` over a `MapField<K,V>` validates each `KeyValuePair<K,V>`. The new `RuleForEachValue(x => x.Map)` validates each value, so `SetValidator<T>()` works for message values. It accepts any `IReadOnlyDictionary<K,V>`. Both name entries by key: `labels["gift"]` and `Warehouses[7]`, through `ValidationPath.Key`. A map is enumerated only when `Count != 0`. **A non-empty `MapField` allocates one enumerator per validation**: the one exception to ADR 0019's zero-allocation guarantee, tested exactly. Reading Google.Protobuf's private `list` field through `UnsafeAccessor` would avoid the allocation, but generated code in user assemblies would then break at run time if Google.Protobuf renamed that field.
4. **Presence.** On a field with a `Has{Name}` property (proto3 `optional`, proto2 `optional`/`required`, and oneof scalar members), `NotNull()` lowers to `Has{Name}` and `Null()` to `!Has{Name}`. On a field that is never null (a non-optional scalar, string, bytes, repeated or map field), `NotNull()` reports IODINE0162. Message and wrapper fields are nullable references or `Nullable<T>`, so the ordinary null checks apply.
5. **OneOf.** `r.OneOf(x => x.PaymentCase).When(Case, rules)….Otherwise(rules)` works for any enumeration member. Each `When` lowers to `if (selector == Case)`, and `Otherwise` lowers to `if (!(selector is A or B …))`. Cases that are neither handled nor covered by `Otherwise` are reported by IODINE0160 (Warning). The `None` member of a protobuf `*OneofCase` enumeration is exempt; every member of any other enumeration must be handled. Duplicate, non-constant and misplaced cases are IODINE0161, IODINE0163 and IODINE0164.
6. **Proto names.** `PathNaming.Proto` and `PathNaming.ProtoJson` resolve names at compile time:
   - When the message's generated C# is in the compilation, as with Grpc.Tools in the same project, the generator reads the embedded descriptor. It follows the message's `Descriptor` property (`MessageTypes[i]` / `NestedTypes[i]`), decodes the base64 literals and matches fields by number. This yields the exact field name and any explicit `json_name`.
   - Otherwise, such as messages from a referenced assembly, the name is derived from the C# name by reversing protoc's naming: `AddressLine1` becomes `address_line1`. The JSON name is the protobuf default lower camel case. An explicit `json_name` can't be seen there. The same rule applies to a compilation reference, so IDE and command-line builds agree.
   - A oneof's case property (`PaymentCase`) is named after the oneof (`payment`). Members of non-protobuf types fall back to the member name (`Proto`) or the camel-cased member name (`ProtoJson`).
7. **Well-known types** need no special handling. Wrappers are nullable primitives; `Timestamp` and `Duration` are messages that implement `IComparable<T>`, so the comparison rules and selectors work on them.

## Alternatives considered

- **Index into maps through `Keys`**: `Keys` allocates a view and a list on every call.
- **Allocation-free maps through `UnsafeAccessor`**: rejected because it depends on Google.Protobuf internals (decision 3).
- **Derive names only, never read descriptors**: wrong for explicit `json_name` and for field names that protoc's naming can't round-trip.
- **Read descriptors from referenced assemblies**: method bodies aren't visible through metadata.
- **A protobuf-specific `OneOf` keyed on the oneof name**: the enumeration form needs no protobuf knowledge, and it also works for any discriminator enumeration.

## Consequences

- New core API: `PathNaming.Proto`, `PathNaming.ProtoJson`, `RuleSet<T>.OneOf`, `IOneOfBuilder<T, TCase>`, `RuleSet<T>.RuleForEachValue`, `ValidationPath.Key`.
- Diagnostics IODINE0160–IODINE0164.
- Proto-named paths of messages from another assembly can differ from the descriptor when a field sets `json_name` or doesn't follow protobuf style. IODINE0162 isn't reported for string and bytes fields of such messages, because wrappers have the same C# types.
