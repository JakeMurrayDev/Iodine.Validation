# ASP.NET Core

`Iodine.Validation.AspNetCore` validates minimal API arguments and turns results into problem details, with a configurable status code and NativeAOT-ready JSON.

## Install

The package is coming to NuGet. Once published:

```bash
dotnet add package Iodine.Validation.AspNetCore --prerelease
```

Until then, add a `ProjectReference` to `src/Iodine.Validation.AspNetCore` next to the core references shown in [Getting started](/guides/getting-started).

## Setup

```csharp
WebApplicationBuilder builder = WebApplication.CreateSlimBuilder(args);

builder.Services.AddIodineValidators();
builder.Services.AddIodineValidation(options =>
{
    options.StatusCode = StatusCodes.Status422UnprocessableEntity;
    options.IncludeWarnings = true;
});
```

`AddIodineValidators()` is [generated in your project](/guides/dependency-injection). `AddIodineValidation()` is needed only to change options; the generated method already calls it.

| Option | Default | Meaning |
|---|---|---|
| `StatusCode` | `400` | Status code of the problem returned by `.Validate<T>()`. |
| `IncludeWarnings` | `false` | Adds `warnings` and `info` sections to that problem. |
| `Culture` | `null` | Culture for messages. `null` uses the request's `CurrentUICulture`. |

Messages use the `IValidationMessageFormatter` registered in DI, if any.

## Automatic validation on .NET 11

On .NET 11, minimal APIs validate endpoint parameters through Microsoft.Extensions.Validation. Iodine plugs into it: once `AddIodineValidators()` has run, every parameter whose type has an Iodine validator is validated before the handler runs.

```csharp
app.MapPost("/orders", (Order order) => Results.Ok());
// an invalid Order gets a 400 validation problem; the handler doesn't run
```

You don't need to call `AddValidation()` for Iodine types. Types without an Iodine validator fall through to the next validation resolver, such as DataAnnotations.

Only errors fail a request. Warnings and info issues are ignored here. To control the status code or include warnings, use `.Validate<T>()`.

## The `.Validate<T>()` endpoint filter

`.Validate<T>()` validates every argument of type `T` and answers with your configured status code:

```csharp
app.MapPost("/orders", (Order order) => Results.Ok())
   .Validate<Order>();
```

It works on .NET 10 and .NET 11. On .NET 11 it takes over validation for that endpoint, so the status code you configured is the one sent. It also adds the response to the endpoint's metadata for OpenAPI.

A `.Validate<T>()` for a type with no validator is a compile-time warning ([IODINE0180](/diagnostics/IODINE0180)). An endpoint with no parameter of type `T` throws on its first request.

Async validators work too: the filter awaits `IAsyncValidator<T>`.

## Problem details by hand

Call a validator yourself and convert the result:

```csharp
app.MapPost("/manual", (Order order, IValidator<Order> validator) =>
{
    ValidationResult result = validator.Validate(order);
    return result.IsValid ? Results.Ok() : result.ToProblem(includeWarnings: true);
}).DisableValidation();
```

On .NET 11, `DisableValidation()` turns off the automatic validation for this endpoint, so your handler sees invalid input and answers for it.

| Method | Returns |
|---|---|
| `ToProblem(formatter?, culture?, includeWarnings = false)` | A `ValidationProblem` (always 400), usable in `Results<...>` return types. |
| `ToProblemDetails(statusCode = 400, formatter?, culture?, includeWarnings = false)` | An `HttpValidationProblemDetails` for any status code. |

The response body looks roughly like this:

```json
{
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "Sku": ["Sku must not be empty."],
    "Quantity": ["Quantity must be greater than 0."]
  },
  "warnings": {
    "Note": ["Note must be 10 characters or fewer."]
  }
}
```

`errors` holds only errors. With `includeWarnings`, the `warnings` and `info` sections hold the other severities, keyed by path the same way. Keys are your validator's paths, so choose a [path naming](/guides/paths) such as `CamelCase` or `Json` to match your JSON.

With `TryValidate` you can pass a [`Validated<T>`](/guides/reading-results) to the rest of your code:

```csharp
if (!validator.TryValidate(order, out Validated<Order> valid, out ValidationResult result))
{
    return result.ToProblem();
}

return Results.Ok(await orders.PlaceAsync(valid));
```

## NativeAOT

The integration is AOT-compatible. `AddIodineValidation()` adds source-generated JSON metadata for `ProblemDetails`, `HttpValidationProblemDetails` and the error dictionary to the HTTP JSON options, so problems serialize with reflection disabled. Your own request types still need your `JsonSerializerContext`:

```csharp
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.TypeInfoResolverChain.Insert(0, AppJsonContext.Default));
```

A NativeAOT minimal API sample is published in CI with trim and AOT warnings as errors.

## Blazor forms and MVC

For forms, use the [Blazor integration](/guides/blazor), which maps each issue to its input field.

There is no MVC model validator provider. In MVC actions or Razor Pages, call the validator and `ToProblem()` directly, as above.

## Related decision records

- [0031: ASP.NET Core integration](/adr/0031-aspnetcore-integration)
- [0012: Packaging and integrations](/adr/0012-packaging-and-integrations)
