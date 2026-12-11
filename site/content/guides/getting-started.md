# Getting started

This page takes you from an empty project to a working validator in a few minutes.

## Requirements

- Your project targets `net10.0` or `net11.0`.
- The repository builds with the .NET 11 SDK.
- C# with nullable reference types is assumed in the examples, but not required.

## Install

Iodine.Validation is at 0.1.0-alpha and the packages are coming to NuGet. Once they are published, you will install them like this:

```bash
dotnet add package Iodine.Validation --prerelease
```

The source generator and analyzers ship inside the `Iodine.Validation` package, so there is nothing else to add.

Until then, clone the repository and reference the projects. Reference the generator as an analyzer, so it runs on your code:

```xml
<ItemGroup>
  <ProjectReference Include="..\Iodine.Validation\src\Iodine.Validation\Iodine.Validation.csproj" />
  <ProjectReference Include="..\Iodine.Validation\src\Iodine.Validation.Generator\Iodine.Validation.Generator.csproj"
                    OutputItemType="Analyzer" ReferenceOutputAssembly="false" />
</ItemGroup>
```

Integration packages are optional and work the same way:

| Package | Use it for |
|---|---|
| `Iodine.Validation` | Validators, rules, results. No package dependencies. |
| `Iodine.Validation.AspNetCore` | Minimal APIs and problem details. See [ASP.NET Core](/guides/aspnetcore). |
| `Iodine.Validation.Blazor` | The `<Validator>` form component. See [Blazor](/guides/blazor). |
| `Iodine.Validation.Grpc` | gRPC status details and a server interceptor. See [gRPC](/guides/grpc). |
| `Iodine.Validation.Testing` | Assertions for any test framework. See [Testing](/guides/testing). |

## Write a validator

Start with a model:

```csharp
public sealed record Address(string City, string PostCode);

public sealed record CreateUser(string Email, string Name, int Age, Address Address);
```

Add a validator for it. Four things are required: the `[Validator]` attribute, `sealed`, `partial`, and a base class of `Validator<T>`.

```csharp
using Iodine.Validation;

[Validator]
public sealed partial class CreateUserValidator : Validator<CreateUser>
{
    static void Rules(RuleSet<CreateUser> r)
    {
        r.RuleFor(x => x.Email).NotEmpty().EmailAddress();
        r.RuleFor(x => x.Name).NotEmpty().MaximumLength(50);
        r.RuleFor(x => x.Age).InclusiveBetween(18, 120);
    }
}
```

If you forget one of them, the build tells you: for example [IODINE0001](/diagnostics/IODINE0001) for a missing `partial`, [IODINE0004](/diagnostics/IODINE0004) for a missing `Rules` method.

## Validate

A validator without constructor dependencies gets a static `Instance`:

```csharp
var user = new CreateUser("ada@example", "", 16, new Address("London", "12345"));

ValidationResult result = CreateUserValidator.Instance.Validate(user);

Console.WriteLine(result.IsValid);   // False
foreach (ValidationError error in result.Errors)
{
    Console.WriteLine($"{error.Path} [{error.Code}]: {error.FormatMessage()}");
}
// Name [NotEmpty]: Name must not be empty.
// Age [InclusiveBetween]: Age must be between 18 and 120.
```

`ada@example` passes `EmailAddress`, which checks the same shape as ASP.NET Core's `EmailAddressAttribute`: one `@` that isn't at either end.

When you only need a yes or no, call `IsValid`. It stops at the first error and builds no paths or messages:

```csharp
if (!CreateUserValidator.Instance.IsValid(user))
{
    return;
}
```

## Validate a nested object

Write a validator for `Address` and apply it with `SetValidator`. Composition is always explicit: a member is never validated just because a validator exists for its type.

```csharp
[Validator]
public sealed partial class AddressValidator : Validator<Address>
{
    static void Rules(RuleSet<Address> r)
    {
        r.RuleFor(x => x.City).NotEmpty();
        r.RuleFor(x => x.PostCode).Length(5, 5);
    }
}

// in CreateUserValidator.Rules
r.RuleFor(x => x.Address).NotNull().SetValidator<AddressValidator>();
```

Errors from the address come back in the same result, at paths such as `Address.City`.

## Look an error up by path

Every validator has a generated `Paths` class with a constant for each path it can report:

```csharp
if (result.TryGetFirst(CreateUserValidator.Paths.Name, out ValidationError error))
{
    nameMessage = error.FormatMessage();
}
```

See [Paths](/guides/paths) and [Reading results](/guides/reading-results).

## Next steps

- [How it works](/guides/how-it-works): what the generator emits and why.
- [Rules](/guides/rules): the full shape of a `Rules` method.
- [Built-in rules](/guides/built-in-rules): the catalog.
- [Dependency injection](/guides/dependency-injection): register every validator with one call.
