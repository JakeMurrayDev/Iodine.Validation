# Paths

Every issue has a path such as `Shipping.City` or `Lines[2].Sku`, resolved at compile time, and every validator gets a generated `Paths` class so you never have to type one.

## Path format

| Value | Path |
|---|---|
| A member | `Email` |
| A nested member | `Shipping.City` |
| A collection element | `Lines[2]`, `Lines[2].Sku` |
| A dictionary entry | `Stock["pears"]`, `Warehouses[7].City` |
| The object itself | `""` (empty string) |

This is the format Microsoft.Extensions.Validation and MVC `ModelState` use, so the paths map directly onto problem details and form fields.

Top-level paths are string literals in the generated code. Prefixes and indices are joined only when an issue is actually added.

## Path naming

By default, path segments are C# member names. Choose another naming on the validator:

```csharp
[Validator(PathNaming = PathNaming.CamelCase)]
public sealed partial class CreateUserValidator : Validator<CreateUser> { ... }
```

| `PathNaming` | `HomeAddress.PostalCode` becomes |
|---|---|
| `Member` (default) | `HomeAddress.PostalCode` |
| `CamelCase` | `homeAddress.postalCode` |
| `Json` | The `[JsonPropertyName]` if present, otherwise the JSON naming policy (camel case by default). |
| `Proto` | The protobuf field name, such as `home_address.postal_code`. See [Protobuf](/guides/protobuf). |
| `ProtoJson` | The protobuf JSON name. |

For `Json`, set the policy with `JsonNamingPolicy`, or point at your `JsonSerializerContext` so paths match your serializer exactly:

```csharp
[Validator(PathNaming = PathNaming.Json, JsonNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower)]
public sealed partial class CreateUserValidator : Validator<CreateUser> { ... }

[Validator(PathNaming = PathNaming.Json, JsonContext = typeof(AppJsonContext))]
public sealed partial class OrderValidator : Validator<Order> { ... }
```

To set a default for every validator in an assembly:

```csharp
[assembly: ValidatorDefaults(PathNaming = PathNaming.CamelCase)]
```

All of this is resolved at compile time. Each validator uses its own naming, including nested ones.

## The generated `Paths` class

Each validator has a nested `public static class Paths` with a `const string` for each path its chains can report, under its naming:

```csharp
[Validator(PathNaming = PathNaming.CamelCase)]
public sealed partial class CreateUserValidator : Validator<CreateUser>
{
    static void Rules(RuleSet<CreateUser> r)
    {
        r.RuleFor(x => x.Email).NotEmpty().EmailAddress();
        r.RuleFor(x => x.HomeAddress.PostalCode).NotEmpty();
        r.RuleForEach(x => x.Phones).NotEmpty();
    }
}

CreateUserValidator.Paths.Email                    // "email"
CreateUserValidator.Paths.HomeAddress_PostalCode   // "homeAddress.postalCode"
CreateUserValidator.Paths.Phones                   // "phones"
CreateUserValidator.Paths.PhonesAt(1)              // "phones[1]"
```

- **Names** are the C# member names joined with `_`. They stay the same when you change the naming; only the values change.
- **Collections** from `RuleForEach` get a constant plus two helpers: `LinesAt(int index)` and `LinesAt(int index, string path)`.
- **Dictionaries** from `RuleForEachValue` get `StockAt<TKey>(TKey key)` and `StockAt<TKey>(TKey key, string path)`.
- The helpers allocate the path string. The constants don't.

Use them with the lookup methods:

```csharp
if (result.TryGetFirst(CreateUserValidator.Paths.Email, out ValidationError error))
{
    emailMessage = error.FormatMessage();
}
```

## Nested validators keep their own `Paths`

A child validator's paths are in its own `Paths` class. Join them with the parent's helper or with `.`:

```csharp
string sku = OrderValidator.Paths.LinesAt(1, OrderLineValidator.Paths.Sku);   // "Lines[1].Sku"
string city = OrderValidator.Paths.Shipping + "." + AddressValidator.Paths.City;   // "Shipping.City"
```

The parent doesn't copy the child's paths, because the child may live in another assembly.

`Paths` leaves out the root path, rules from `Include` (they're in the included validator's `Paths`), and object-level rules. `Case` blocks on a member add constants such as `Pet_Barks`. If two names collide, later ones get a `_2`, `_3` suffix. The class is always generated, even when empty.

## `WithPath`

`WithPath` gives a chain a fixed path. Its typical use is a form model that wraps values, where the member path would be `Email.Value` but the form and the API expect `Email`:

```csharp
public sealed class Field<T>(T value)
{
    public T Value { get; } = value;
}

public sealed record SignUpForm(Field<string> Email, Field<string> DisplayName);

[Validator(PathNaming = PathNaming.CamelCase)]
public sealed partial class SignUpFormValidator : Validator<SignUpForm>
{
    static void Rules(RuleSet<SignUpForm> r)
    {
        r.RuleFor(x => x.Email.Value).NotEmpty().EmailAddress().WithPath("Email");
        r.RuleFor(x => x.DisplayName.Value).NotEmpty().WithPath("profile.displayName").WithName("Shown name");
    }
}
```

- The path is used **verbatim**. Path naming isn't applied, so `WithPath("Email")` reports `Email` even under `CamelCase`.
- The argument must be a constant ([IODINE0044](/diagnostics/IODINE0044)).
- It can be a nested path. Indices, keys and child paths are appended to it.
- `Paths` lists it: `SignUpFormValidator.Paths.Email` and `SignUpFormValidator.Paths.Profile_DisplayName`.
- The display name defaults to the last segment, so `"profile.displayName"` reads as `displayName` unless `WithName` or `[Display]` says otherwise.
- `PropertyName` and the localization keys still use the member path (`Email.Value`).

## Resolving a path back to a member

Every generated validator implements `IValidationPathResolver<T>`. Its `TryResolvePath(in T instance, ReadOnlySpan<char> path, out object? owner, out string? member)` finds the object and member a path refers to. For `Lines[2].Sku`, the owner is the third line and the member is `Sku`. A `WithPath` path resolves to the member it selects.

This is what lets the [Blazor](/guides/blazor) component show each issue next to the right input, without reflection. It works under NativeAOT and is trimmed away if nothing uses it. Lookups in lists, arrays and string-keyed dictionaries don't allocate.

## Related decision records

- [0020: Error shaping and path naming](/adr/0020-error-shaping-and-path-naming)
- [0039: Generated paths and WithPath](/adr/0039-generated-paths-and-withpath)
- [0040: Blazor integration and path resolution](/adr/0040-blazor-integration)
