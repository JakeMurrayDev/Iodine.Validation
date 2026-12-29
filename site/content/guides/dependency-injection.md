# Dependency injection

When your project references the DI abstractions, the generator writes an `AddIodineValidators()` method that registers every validator in the project, with no assembly scanning.

## Registering validators

Reference `Microsoft.Extensions.DependencyInjection.Abstractions` (ASP.NET Core and most hosts already do), then call the generated method:

```csharp
builder.Services.AddIodineValidators();
```

The method is a plain list of `TryAdd` calls, generated at compile time. For each validator it registers:

- the validator class itself;
- `IAsyncValidator<T>`, for every validator;
- `IValidator<T>`, for validators without async rules.

```csharp
public sealed class OrderService(IValidator<Order> validator)
{
    public bool CanSubmit(Order order) => validator.IsValid(order);
}
```

Because the registrations use `TryAdd`, calling the method twice, or registering a validator yourself first, is harmless.

## Lifetimes

Validators are registered as singletons by default. They hold no state of their own, so one instance can serve every request. Change the lifetime with the `Lifetime` property:

```csharp
[Validator(Lifetime = ValidatorLifetime.Scoped)]
public sealed partial class AccountValidator(AccountDirectory directory) : Validator<Account> { ... }
```

`ValidatorLifetime` has `Singleton`, `Scoped` and `Transient`, matching `ServiceLifetime`. It's defined in the core package so the core doesn't depend on the DI abstractions.

Pick `Scoped` when a validator depends on a scoped service, such as a `DbContext`. A singleton that depends on a scoped service fails the container's scope validation.

## Constructor dependencies

Validators support constructor injection, including primary constructors. A parent can receive a child validator through its constructor.

```csharp
[Validator(Lifetime = ValidatorLifetime.Scoped)]
public sealed partial class AddressValidator(PostCodeDirectory directory) : Validator<Address> { ... }

[Validator(Lifetime = ValidatorLifetime.Scoped)]
public sealed partial class OrderValidator(AddressValidator addresses) : Validator<Order>
{
    static void Rules(RuleSet<Order> r) => r.RuleFor(x => x.Shipping).SetValidator<AddressValidator>();
}
```

The generator finds the parameter by its type. Without it, you get [IODINE0062](/diagnostics/IODINE0062).

## Calling an injected service

Declare `Rules` without `static` to use the validator's instance methods. Register `IUserRepository` with the container and resolve the validator in a request scope.

```csharp
[Validator(Lifetime = ValidatorLifetime.Scoped)]
public sealed partial class CreateUserValidator(IUserRepository users) : Validator<CreateUser>
{
    void Rules(RuleSet<CreateUser> r)
    {
        r.RuleFor(x => x.Email).NotEmpty().EmailAddress()
            .MustAsync(IsAvailable).WithMessage("Email is already registered.");
    }

    private ValueTask<bool> IsAvailable(string? email, CancellationToken ct) =>
        email is null ? new(false) : users.IsEmailAvailableAsync(email, ct);
}
```

The generated validator calls `IsAvailable` directly and passes the cancellation token. Expression lambdas can also read injected services, for example `Must(count => count <= limits.Maximum)`. For a service method, use a lambda or a validator method like the one above. Reusable `[Rule]` methods remain static. Keep checks sequential when they share a database context.

## `Instance` versus DI

A validator with no constructor parameters also gets a static `Instance`. You can use it anywhere, including from code that has no container:

```csharp
ValidationResult result = CreateUserValidator.Instance.Validate(user);
```

`AddIodineValidators()` registers the validator type itself, so the container creates its own instance. Both work the same; there is no per-instance state.

## Validators in a class library

`AddIodineValidators()` is generated as an `internal` method in each project that declares validators. If your validators live in a class library, expose a public method from that library:

```csharp
using Microsoft.Extensions.DependencyInjection;

namespace Shop.Validation;

public static class ShopValidationServiceCollectionExtensions
{
    public static IServiceCollection AddShopValidators(this IServiceCollection services) =>
        services.AddIodineValidators();
}
```

Then call `AddShopValidators()` from the application.

## With the integrations

- **ASP.NET Core**: when the project also references `Iodine.Validation.AspNetCore`, `AddIodineValidators()` registers each model with the minimal API validation pipeline. See [ASP.NET Core](/guides/aspnetcore).
- **Blazor**: the `<Validator>` component resolves `IAsyncValidator<TModel>`. See [Blazor](/guides/blazor).
- **gRPC**: the interceptor resolves `IAsyncValidator<TRequest>` from the call's services. See [gRPC](/guides/grpc).
- **Message formatter**: register an `IValidationMessageFormatter` and the integrations use it for every message. See [Messages and severity](/guides/messages-and-severity).

## Related decision records

- [0005: Sealed instance validators and DI](/adr/0005-sealed-instance-validators-and-di)
- [0025: A core ValidatorLifetime enumeration](/adr/0025-core-validator-lifetime)
