# Introduction

Iodine.Validation is a .NET validation library with a fluent style, where a source generator turns your rules into plain C# at build time.

## What it looks like

You write a validator as a `sealed partial` class with a static `Rules` method:

```csharp
using Iodine.Validation;

public sealed record CreateUser(string Email, string Name, int Age);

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

Then you call the generated methods:

```csharp
ValidationResult result = CreateUserValidator.Instance.Validate(user);

if (!result.IsValid)
{
    foreach (ValidationError error in result.Errors)
    {
        Console.WriteLine($"{error.Path}: {error.FormatMessage()}");
    }
}
```

If you have used FluentValidation, this should look familiar. The difference is what happens to `Rules`.

## Rules never run

`Rules` is a specification, not code that executes. The generator reads it at compile time and emits the validation code you would have written by hand: direct property reads, direct calls to rule methods, plain `if` statements and span-based loops. `Rules` itself is never called, and `RuleSet<T>` can't even be constructed.

That has a few consequences:

- **No reflection, no expression trees, no delegates at run time.** Validators work under NativeAOT and trimming.
- **No allocation on success.** Validating valid input allocates 0 bytes, including nested objects and collections. Tests enforce this.
- **Mistakes are compile errors.** A condition in the wrong place, a lambda that captures a local, or an unknown rule produces an `IODINE####` diagnostic with its own documentation page. Nothing is silently ignored.

Read [How it works](/guides/how-it-works) for the details.

## What you get

- A catalog of [built-in rules](/guides/built-in-rules) for strings, numbers, comparisons, enumerations and collections.
- [Custom rules](/guides/custom-rules) as `[Rule]` static methods, which work exactly like built-ins, and inline `Must` checks.
- [Conditions](/guides/conditions), cross-property comparisons and object-level rules.
- [Nested validators, collections and dictionaries](/guides/collections-and-nesting), all producing one result.
- Typed [rule sets](/guides/rule-sets) and rules per case of a union or class hierarchy.
- [Severity](/guides/messages-and-severity): errors, warnings and info, with lazy, localizable messages.
- [Async rules](/guides/async), sequential by default, parallel when you ask.
- [Results](/guides/reading-results) that are structs, with lookups by path that don't allocate, and a generated [`Paths` class](/guides/paths) per validator.
- Integrations for [dependency injection](/guides/dependency-injection), [ASP.NET Core](/guides/aspnetcore), [Blazor](/guides/blazor), [gRPC](/guides/grpc) and [tests](/guides/testing).
- [DataAnnotations lowering](/guides/dataannotations) and [protobuf support](/guides/protobuf).

## Performance at a glance

On the benchmark machine, validating a flat model with seven rules takes about 3.9 ns and allocates nothing, the same as a hand-written `if` chain. FluentValidation 12 takes about 118 ns and allocates 696 bytes for the same rules. See [Benchmarks](/benchmarks) for the full tables and [Performance guarantees](/guides/performance) for how they are enforced.

## Status

Iodine.Validation is at version **1.0.0-rc.1**, a release candidate, and the packages are on [NuGet](https://www.nuget.org/packages/Iodine.Validation). Install them as shown in [Getting started](/guides/getting-started). The API may still change before 1.0.0; please report bugs in the [issue tracker](https://github.com/JakeMurrayDev/Iodine.Validation/issues).

The design is recorded in decision records, starting with [Rules are a compile-time spec](/adr/0001-rules-are-a-compile-time-spec).

## Try it

The [playground](/playground) on this site runs a validator in your browser with Blazor WebAssembly.
