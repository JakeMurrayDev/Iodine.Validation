# 0035. gRPC integration

- Status: Accepted (refines ADR 0021)
- Date: 2026-12-09

## Context

ADR 0021 lists `Iodine.Validation.Grpc` for after v1: `ToBadRequest()`, `ToRpcException()` and a server interceptor. It doesn't say how errors map to `google.rpc.BadRequest`, what the interceptor does with streams or with messages that have no validator, or where validators come from.

## Decision

1. **Separate package** `Iodine.Validation.Grpc` (`net10.0;net11.0`, AOT-compatible). It depends on `Google.Api.CommonProtos` (`BadRequest`), `Grpc.StatusProto` (`Status.ToRpcException()`) and `Grpc.AspNetCore.Server` (interceptor registration, request services). The core stays dependency-free (ADR 0012).
2. **Shaping.** `ToBadRequest()` makes one `FieldViolation` per `Error` issue (ADR 0009): `field` is the path, `description` the formatted message, `reason` the rule's code. Warnings and information are dropped; gRPC has nowhere to put them. `ToRpcStatus()` wraps it in a `google.rpc.Status` with `INVALID_ARGUMENT`, and `ToRpcException()` turns that into an `RpcException` with rich details. Paths are whatever the validator's path naming produces; `PathNaming.Proto` gives the `lines[2].sku` form AIP-193 expects. The formatter and culture are parameters, defaulting to rule templates and the invariant culture, as in the core.
3. **Interceptor.** `services.AddGrpc().AddIodineValidation()` adds one interceptor (idempotent). It resolves `IAsyncValidator<TRequest>` from the call's request services, so every lifetime works, and every generated validator, sync or async, is registered as one.
   - Unary and server-streaming requests are validated before the service method runs.
   - Client and duplex streams are validated per message as the service reads it; the first invalid message fails the call. Messages already handled stay handled.
   - An invalid call fails with `INVALID_ARGUMENT` and the `BadRequest` details, formatted with the `IValidationMessageFormatter` in DI, if any, and `IodineGrpcValidationOptions.Culture` (default: the call's `CurrentUICulture`).
4. **Messages without a validator pass by default.** A service-wide interceptor sees every message type, including `google.protobuf.Empty`, so requiring a validator for each would make the interceptor unusable. `RequireValidator = true` turns a missing registration into an `INTERNAL` failure for applications that want ADR 0012's "no silent no-ops" across the board.

## Alternatives considered

- **Attribute or per-method opt-in** — gRPC services are generated; there's no handler to annotate, and a per-method list repeats the proto.
- **Fail on missing validators by default** — every message would need a validator, even empty ones.
- **Warnings as `google.rpc.LocalizedMessage` or trailers** — no standard shape; clients wouldn't read them.
- **Validate whole client streams before the service runs** — buffers the stream and breaks streaming.

## Consequences

- gRPC services validate requests with `AddIodineValidators()` and `AddGrpc().AddIodineValidation()`.
- The package version follows `Grpc.AspNetCore.Server`'s; the Blazor integration (DEFERRED.md) is unaffected.
