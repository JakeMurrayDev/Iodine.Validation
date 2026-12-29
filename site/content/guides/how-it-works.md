# How it works

The generator reads your `Rules` method as syntax at compile time and writes the validation code into the other half of your `partial` class.

## The compile-time specification

A validator declares its rules in a static or instance `void Rules(RuleSet<T> r)` method. The following validator checks an address.

```csharp
[Validator]
public sealed partial class AddressValidator : Validator<Address>
{
    static void Rules(RuleSet<Address> r)
    {
        r.RuleFor(x => x.City).NotEmpty().MaximumLength(50);
        r.RuleFor(x => x.PostCode).Matches(PostCodePattern());
    }

    [GeneratedRegex("^[0-9]{5}$")]
    private static partial Regex PostCodePattern();
}
```

The incremental source generator reads this method's syntax tree. It never runs it. The builder methods on `RuleSet<T>` and `IRuleBuilder<T, TProperty>` exist so that your editor gives you IntelliSense and the compiler type-checks your rules. `RuleSet<T>` has no public constructor, so `Rules` can't be called even by accident.

Because the generator only sees syntax, `Rules` may contain only what it can analyze. That set is called the Rules contract and is described in [Rules](/guides/rules). Anything outside it is a compile error, never a silent no-op.

## What the generator emits

For each validator, the generator adds members to your class. A simplified version of the code for `AddressValidator` looks like this:

```csharp
partial class AddressValidator : IValidator<Address>, IAsyncValidator<Address>, IValidationPathResolver<Address>
{
    [Flags] public enum Sets { Default = 1 }

    public static class Paths
    {
        public const string City = "City";
        public const string PostCode = "PostCode";
    }

    public static AddressValidator Instance { get; } = new();

    // one descriptor per rule call site, created once
    private static readonly RuleDescriptor __rule0 = new RuleDescriptor("NotEmpty", "City", "City", "{DisplayName} must not be empty.", ...);

    public ValidationResult Validate(in Address value, Sets sets = Sets.Default) { ... }
    public bool IsValid(in Address value) { ... }
    public bool TryValidate(in Address value, out Validated<Address> validated, out ValidationResult result) { ... }

    private void ValidateCore(in Address __instance, ref ErrorCollector __collector, Sets __sets)
    {
        if ((__sets & Sets.Default) != 0)
        {
            var __value = __instance.City;
            if (!PresenceRules.NotEmpty(__value))
            {
                __collector.Add("City", __rule0);
            }
            else if (!StringRules.MaximumLength(__value, 50))
            {
                __collector.Add("City", __rule1);
            }
            ...
        }
    }
}
```

The full list of generated members:

| Member | Purpose |
|---|---|
| `Validate(in T, Sets sets = Sets.Default)` | Runs every rule and returns a `ValidationResult`. |
| `IsValid(in T)` | Returns `false` at the first error. Builds no paths, formats nothing, skips warning and info rules. |
| `TryValidate(in T, out Validated<T>, out ValidationResult)` | Validates and, on success, returns a [`Validated<T>`](/guides/reading-results) proof. |
| `ValidateAsync`, `IsValidAsync`, `TryValidateAsync` | Generated as public methods on validators with [async rules](/guides/async). Sync validators implement them through `IAsyncValidator<T>`. |
| `Instance` | A shared instance, generated when the validator has no constructor dependencies. |
| `Sets` | A `[Flags]` enumeration of the validator's [rule sets](/guides/rule-sets). |
| `Paths` | A `const string` for each path the validator can report. See [Paths](/guides/paths). |
| `IValidationPathResolver<T>` | Maps a path back to the object and member it came from. Used by the [Blazor](/guides/blazor) component. |
| `ValidateInto` | Infrastructure for composing validators, hidden from IntelliSense. |

When your project references `Microsoft.Extensions.DependencyInjection.Abstractions`, the generator also emits `AddIodineValidators()`. See [Dependency injection](/guides/dependency-injection).

## Straight-line code

Everything inside `Rules` becomes ordinary C#:

- A selector such as `x => x.Address.City` becomes a member read. A `null` in the middle skips the chain.
- A rule such as `MaximumLength(50)` becomes a direct call to a static `[Rule]` method, which the JIT can inline.
- A lambda in `Must(q => q % 2 == 0)` has its body inlined. No delegate is created.
- Conditions become `if` statements. Rule sets become bit tests on the `Sets` flags.
- Collections are walked as spans when they are arrays or `List<T>`, and by index or struct enumerator when possible.
- Cascade and stop modes are decided at compile time, so each mode produces its own code with no runtime flags.

## Errors without strings

An error is a `ValidationError` struct: a path, a reference to the rule's `RuleDescriptor`, a severity and, if you opt in, the attempted value. The descriptor is a `static readonly` object created once per rule call site. It holds the code, display name, localization keys, default message template and arguments.

No message is formatted during validation. You call `FormatMessage()` when you need text, and the result is cached on the descriptor. See [Messages and severity](/guides/messages-and-severity).

Paths are string literals for top-level members. For nested objects and collection elements, the prefix or index is joined only when an error is actually added.

## Allocation-free on success

A `ValidationResult` holds a single nullable reference to its issues. When there are none, the reference is `null` and nothing is allocated. Nested validators share one error collector passed by `ref`, so a whole object graph produces one result, and the collector's buffer is only allocated when the first issue is added.

On invalid input, validation allocates the result's issues array, plus path strings for nested or indexed paths, plus boxed attempted values if you opted in.

A few rules have documented exceptions, such as `Url`, which parses a `Uri`. They are listed in [Performance guarantees](/guides/performance#documented-exceptions).

## NativeAOT and trimming

The runtime library sets `IsAotCompatible`. It uses no reflection, no expression trees, no `MakeGenericType` and no assembly scanning. Generated code is plain C#. A NativeAOT sample app is published in CI with trim and AOT warnings treated as errors, and so is a minimal API sample for the ASP.NET Core integration.

## Integrations light up by reference

The core package has no dependencies. The generator checks what your project references and emits extra code only when it applies:

- `Microsoft.Extensions.DependencyInjection.Abstractions`: `AddIodineValidators()`.
- `Iodine.Validation.AspNetCore`: registration with the minimal API validation pipeline.
- `Google.Protobuf`: protobuf-aware collection loops, presence checks and proto path names. See [Protobuf](/guides/protobuf).

## Related decision records

- [0001: Rules are a compile-time specification](/adr/0001-rules-are-a-compile-time-spec)
- [0016: The Rules contract](/adr/0016-rules-contract)
- [0007: Struct errors and lazy messages](/adr/0007-struct-errors-and-lazy-messages)
- [0019: Performance guarantees](/adr/0019-performance-guarantees)
