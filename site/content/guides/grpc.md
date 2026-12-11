# gRPC

`Iodine.Validation.Grpc` validates incoming gRPC requests with a server interceptor and reports failures as `INVALID_ARGUMENT` with standard `google.rpc.BadRequest` details.

## Install

The package is coming to NuGet. Once published:

```bash
dotnet add package Iodine.Validation.Grpc --prerelease
```

Until then, reference `src/Iodine.Validation.Grpc` next to the core references from [Getting started](/guides/getting-started). The package depends on `Grpc.AspNetCore.Server`, `Google.Api.CommonProtos` and `Grpc.StatusProto`. It targets .NET 10 and .NET 11 and is AOT-compatible.

## Validators for messages

Write validators for your generated message types like any other type. `PathNaming.Proto` reports paths with protobuf field names, the `lines[2].sku` form that Google's API guidelines (AIP-193) expect.

Take a `Signup` message with the fields `user_name`, `email_address` and `repeated Tag tags`, where `Tag` has a `tag_name` field. protoc generates C# properties named `UserName`, `EmailAddress`, `Tags` and `TagName`:

```csharp
[Validator(PathNaming = PathNaming.Proto)]
public sealed partial class SignupValidator : Validator<Signup>
{
    static void Rules(RuleSet<Signup> r)
    {
        r.RuleFor(x => x.UserName).NotEmpty();
        r.RuleFor(x => x.EmailAddress).EmailAddress();
        r.RuleForEach(x => x.Tags).SetValidator<TagValidator>();
    }
}

[Validator(PathNaming = PathNaming.Proto)]
public sealed partial class TagValidator : Validator<Tag>
{
    static void Rules(RuleSet<Tag> r) => r.RuleFor(x => x.TagName).NotEmpty();
}
```

See [Protobuf](/guides/protobuf) for repeated fields, maps, presence and `oneof`.

## The interceptor

```csharp
builder.Services.AddGrpc().AddIodineValidation();
builder.Services.AddIodineValidators();

app.MapGrpcService<SignupsService>();
```

The interceptor resolves `IAsyncValidator<TRequest>` from the call's request services, so every validator lifetime works, and every generated validator, sync or async, is registered as one.

- **Unary and server-streaming calls**: the request is validated before your service method runs.
- **Client-streaming and duplex calls**: each message is validated as your service reads it. The first invalid message fails the call; messages already handled stay handled.
- **Warnings and info issues** never fail a call.

An invalid call fails with `StatusCode.InvalidArgument`, the status message `The request is invalid.`, and a `BadRequest` detail with one field violation per error:

| `FieldViolation` field | Value |
|---|---|
| `field` | The issue's path, such as `tags[1].tag_name`. |
| `description` | The formatted message. |
| `reason` | The rule's code, such as `NotEmpty`. |

## Options

```csharp
builder.Services.AddGrpc().AddIodineValidation(options =>
{
    options.Message = "The signup is invalid.";
    options.RequireValidator = true;
});
```

| Option | Default | Meaning |
|---|---|---|
| `Message` | `null` | The status message of rejected calls. `null` uses `The request is invalid.` |
| `RequireValidator` | `false` | When `true`, a request type with no registered validator fails with `INTERNAL`. |
| `Culture` | `null` | Culture for messages. `null` uses the call's `CurrentUICulture`. |

By default, messages without a validator pass through unvalidated. A service-wide interceptor sees every message type, including `google.protobuf.Empty`, so requiring a validator for each would be impractical. Turn on `RequireValidator` if you'd rather a forgotten registration fail loudly.

Messages use the `IValidationMessageFormatter` registered in DI, if any.

## Reading the details on the client

```csharp
try
{
    await client.RegisterAsync(signup);
}
catch (RpcException exception) when (exception.StatusCode == StatusCode.InvalidArgument)
{
    BadRequest? badRequest = exception.GetRpcStatus()?.GetDetail<BadRequest>();
    foreach (BadRequest.Types.FieldViolation violation in badRequest?.FieldViolations ?? [])
    {
        Console.WriteLine($"{violation.Field}: {violation.Description}");
    }
}
```

`GetRpcStatus()` comes from `Grpc.StatusProto` and `BadRequest` from `Google.Api.CommonProtos`.

## Shaping results yourself

To validate inside a service method, convert the result directly:

| Method | Returns |
|---|---|
| `ToBadRequest(formatter?, culture?)` | A `Google.Rpc.BadRequest` with one violation per error. |
| `ToRpcStatus(message?, formatter?, culture?)` | A `Google.Rpc.Status` with code `INVALID_ARGUMENT` and the `BadRequest` detail. |
| `ToRpcException(message?, formatter?, culture?)` | An `RpcException` with that status, ready to throw. |

```csharp
ValidationResult result = SignupValidator.Instance.Validate(request);
if (!result.IsValid)
{
    throw result.ToRpcException("The signup is invalid.");
}
```

Without a culture, these use the invariant culture, like `FormatMessage`. The default status message is available as `ValidationResultGrpcExtensions.DefaultMessage`.

## Related decision records

- [0035: gRPC integration](/adr/0035-grpc-integration)
- [0021: Protobuf support](/adr/0021-protobuf-support)
