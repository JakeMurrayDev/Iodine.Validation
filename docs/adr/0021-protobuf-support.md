# 0021. Protobuf support

- Status: Accepted
- Date: 2026-12-05

## Context

"Protobuf support" covers three distinct things:
1. Validating `Google.Protobuf`-generated C# messages — same concept as any type.
2. Emitting gRPC rich errors (`google.rpc.BadRequest`) — an output integration.
3. Rules declared in `.proto` files (Buf's protovalidate, CEL) — a different concept: schema-owned, runtime-evaluated rules.

## Decision

**v1: protobuf-aware lowering** (generator only, no new package), lit up when `Google.Protobuf` is referenced:
- `RepeatedField<T>` / `MapField<K,V>` iterated **by index** (`Count` + indexer) — their `GetEnumerator` returns an interface and would allocate.
- **Field presence** — `NotNull()` on proto3 `optional` / proto2 fields checks `HasX`.
- **`oneof`** — enum-based case form with exhaustiveness checking:
  `.OneOf(x => x.PaymentCase).When(PaymentOneofCase.Card, r => ...)`.
- Well-known wrappers (`StringValue` etc.) surface as nullable primitives — no special handling.
- Path naming `PathNaming.Proto` / `PathNaming.ProtoJson` (ADR 0020).

**After v1:** `Iodine.Validation.Grpc` — `ToBadRequest()` (`FieldViolations`), `ToRpcException()` (`InvalidArgument` + rich status details), server interceptor.

**Out of scope:** protovalidate / `.proto`-declared rules. They conflict with C# `Rules` as the single compile-time source of truth, and CEL evaluation isn't the zero-allocation path.
