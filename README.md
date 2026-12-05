# Iodine.Validation

Source-generated, NativeAOT-compatible, allocation-free-on-success validation for .NET, with a fluent authoring style.

```csharp
[Validator]
public sealed partial class CreateUserValidator : Validator<CreateUser>
{
    static void Rules(RuleSet<CreateUser> r)
    {
        r.RuleFor(x => x.Email).NotEmpty().EmailAddress();
        r.RuleFor(x => x.Age).InclusiveBetween(18, 120);
    }
}
```

`Rules` is a compile-time specification: the generator reads it and emits the code you would have written by hand. It never runs.

> Status: **pre-alpha scaffold**. The design is documented; implementation is in progress.

## Docs

- [Context & glossary](docs/CONTEXT.md)
- [Architecture decisions](docs/adr/README.md)
- [Deferred / out of scope](docs/DEFERRED.md)

## Build

```bash
dotnet build
dotnet test
```

Requires the .NET 11 SDK (targets `net10.0` and `net11.0`).

## License

MIT
