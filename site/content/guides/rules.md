# Rules

A validator's rules live in one `Rules` method, written as chains that start with `RuleFor` and list rules in the order they run.

## The validator class

```csharp
[Validator]
public sealed partial class OrderValidator : Validator<Order>
{
    static void Rules(RuleSet<Order> r)
    {
        r.RuleFor(x => x.Customer).NotEmpty().MaximumLength(100);
        r.RuleFor(x => x.Email).NotEmpty().EmailAddress();
        r.RuleFor(x => x.Total).GreaterThan(0m);
        r.RuleFor(x => x.Status).IsInEnum();
    }
}
```

The class must:

- have the `[Validator]` attribute;
- be `sealed` ([IODINE0002](/diagnostics/IODINE0002)) and `partial` ([IODINE0001](/diagnostics/IODINE0001));
- derive from `Validator<T>` ([IODINE0003](/diagnostics/IODINE0003));
- declare exactly one `void Rules(RuleSet<T> r)`, optionally static ([IODINE0004](/diagnostics/IODINE0004), [IODINE0005](/diagnostics/IODINE0005), [IODINE0006](/diagnostics/IODINE0006)).

The parameter name doesn't matter; `r` is the convention. A one-line body can use `=>`:

```csharp
static void Rules(RuleSet<OrderLine> r) => r.RuleFor(x => x.Sku).NotEmpty();
```

## Rule chains

`RuleFor(selector)` starts a chain for one value. Each rule you add after it is checked in order:

```csharp
r.RuleFor(x => x.Sku).NotEmpty().Length(3, 8);
```

By default a chain **stops at its first failure**. For an empty `Sku`, you get one `NotEmpty` error, not a `Length` error as well. Different chains are independent: every chain runs, so you see every invalid property at once. Both behaviors can be changed; see [Conditions and execution](/guides/conditions).

You can write several chains for the same member. They run separately:

```csharp
r.RuleFor(x => x.Name).NotEmpty();
r.RuleFor(x => x.Name).MaximumLength(20).WithSeverity(Severity.Warning);
```

Most rules let `null` pass; the exceptions are `NotNull`, `NotEmpty`, `Equal` and `NotEqual` (see [Built-in rules](/guides/built-in-rules)). Add `NotNull()` or `NotEmpty()` when a value is required.

## Selectors

A selector is a lambda that reads a member chain: `x => x.Email` or `x => x.Shipping.City`. Properties and fields are allowed. Method calls, indexers and computed expressions are not ([IODINE0020](/diagnostics/IODINE0020)).

A nested selector is null-guarded. If `x.Shipping` is `null`, the chain for `x => x.Shipping.City` is skipped. Validate the parent with `NotNull()` if it must be present.

The error path follows the selector: `x => x.Shipping.City` reports at `Shipping.City`.

## Rule arguments

A rule argument is anything after the value, such as `50` in `MaximumLength(50)`. It must be one of:

- a **constant**, such as `50`, `"USD"` or `nameof(...)`;
- a **static member**, such as a `static readonly` field or a `[GeneratedRegex]` method, read once;
- a **selector** on the validated object, for [cross-property comparisons](/guides/conditions) such as `GreaterThan(x => x.Start)`.

A local variable or an instance member isn't allowed ([IODINE0031](/diagnostics/IODINE0031)). Logic that depends on more than this belongs in [`Must`](/guides/custom-rules).

## Chain modifiers

Some calls change the rule just before them:

| Modifier | Effect |
|---|---|
| `WithMessage("...")` | Replaces the message template of the previous rule. |
| `WithCode("...")` | Replaces the error code of the previous rule. |
| `WithSeverity(Severity.Warning)` | Sets the severity of the previous rule. |

Put them right after the rule they modify ([IODINE0045](/diagnostics/IODINE0045)):

```csharp
r.RuleFor(x => x.Total).InclusiveBetween(0m, 10_000m).WithMessage("Orders are limited to 10,000.");
```

Other calls apply to the whole chain:

| Modifier | Effect |
|---|---|
| `When(...)`, `Unless(...)` | Run the chain only if a condition holds. Must come before the rules. |
| `Cascade(Cascade.Continue)` | Keep checking rules after one fails. |
| `WithName("...")` | Sets the display name used in messages. |
| `WithPath("...")` | Reports the chain's issues at a fixed path. See [Paths](/guides/paths). |
| `IncludeValue()` | Captures the failing value in `ValidationError.AttemptedValue`. |
| `SetValidator<TValidator>()` | Validates the value with another validator. |

All modifier arguments must be constants ([IODINE0044](/diagnostics/IODINE0044)).

## Object-level rules

`r.Must(...)` checks the whole instance. Use it for rules that involve several members and don't belong to one of them:

```csharp
r.Must(x => x.Lines.Count < 100).WithMessage("Too many lines.");
```

An object-level rule reports at the root path, `""`, and is [skipped when a property already has an error](/guides/conditions#object-level-rules-are-skipped-on-invalid-properties).

## The Rules contract

Since `Rules` is read as syntax, it may contain only:

- expression statements that call methods on `r`, or on the parameter of a block such as `When`, `RuleSet`, `Case` or `Parallel`;
- member-access selectors;
- constant, static or selector arguments;
- lambdas that use only their own parameters, constants and static members.

Locals, `if`, loops, `try` and calls to helper methods are compile errors ([IODINE0010](/diagnostics/IODINE0010), [IODINE0011](/diagnostics/IODINE0011)). A lambda that captures `r` or a local is [IODINE0041](/diagnostics/IODINE0041). To reuse rules, use [`Include`](/guides/collections-and-nesting). To branch, use [`When`](/guides/conditions) or [rule sets](/guides/rule-sets).

An empty chain such as `r.RuleFor(x => x.Sku);` is a warning ([IODINE0013](/diagnostics/IODINE0013)).

## Validator settings

The `[Validator]` attribute takes compile-time settings:

```csharp
[Validator(StopOnFirstFailure = true, PathNaming = PathNaming.CamelCase, Lifetime = ValidatorLifetime.Scoped)]
public sealed partial class OrderValidator : Validator<Order> { ... }
```

| Property | Meaning |
|---|---|
| `StopOnFirstFailure` | Stop after the first chain that produces an error. |
| `PathNaming` | How member names become path segments. See [Paths](/guides/paths). |
| `JsonNamingPolicy`, `JsonContext` | The JSON naming used by `PathNaming.Json`. |
| `IncludeValues` | Capture attempted values for every rule. |
| `Lifetime` | The lifetime `AddIodineValidators()` registers. |
| `AsyncExecution` | Run async rules sequentially (default) or in parallel. |

`[assembly: ValidatorDefaults(...)]` sets `PathNaming`, `JsonNamingPolicy` and `JsonContext` for every validator in an assembly.

See [The Rules contract](/adr/0016-rules-contract) for the full decision.
