# IODINE0162: NotNull on a protobuf field without presence

Severity: Warning

## Cause

`NotNull()` is applied to a protobuf field that can never be null: a scalar, string, bytes, repeated or map field without `optional`. An unset field reads as its default value (`0`, `""`, an empty collection), so the rule always passes (ADR 0030).

On a field with presence (proto3 `optional`, proto2 `optional`/`required`, or a oneof member), `NotNull()` checks the generated `Has{Name}` property instead.

## Example

```proto
message Order { string order_id = 1; }
```

```csharp
r.RuleFor(x => x.OrderId).NotNull();   // IODINE0162
```

## How to fix

Use `NotEmpty()` to reject the default value, or declare the field `optional` so that `NotNull()` checks `HasOrderId`.
