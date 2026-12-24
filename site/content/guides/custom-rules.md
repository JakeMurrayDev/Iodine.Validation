# Custom rules

You add your own checks either as reusable `[Rule]` methods, which become builder methods like the built-ins, or inline with `Must`.

## `[Rule]` methods

A rule is a static method that returns `bool` and has the `[Rule]` attribute. The first parameter is the value to check. Any further parameters are rule arguments.

```csharp
using Iodine.Validation;

public static class SkuRules
{
    [Rule(Code = "Sku", Message = "{DisplayName} must be a valid SKU.")]
    public static bool IsSku(string? value) =>
        value is null || (value.Length == 8 && char.IsLetter(value[0]));

    [Rule(Message = "{DisplayName} must be a multiple of {Factor}.")]
    public static bool MultipleOf(int value, int factor) => value % factor == 0;
}
```

The generator emits a builder method for each rule, in a class named after yours (`SkuRulesRuleBuilderExtensions`) in the same namespace. You use it like any built-in:

```csharp
r.RuleFor(x => x.Sku).NotEmpty().IsSku();
r.RuleFor(x => x.Quantity).MultipleOf(4);
```

At the call site, the generator emits a direct call: `SkuRules.MultipleOf(__value, 4)`. The JIT can inline it. Nothing is allocated.

### Codes and messages

- `Code` is the error code. It defaults to the method name.
- `Message` is the default template. It can name the extra parameters in braces: `{Factor}` above is the `factor` argument, with the first letter capitalized.
- Without `Message`, the template is `{DisplayName} is invalid.`

The usual placeholders work too: `{DisplayName}`, `{PropertyName}` and `{PropertyValue}`. See [Messages and severity](/guides/messages-and-severity).

### Requirements

The generator checks rule methods and reports a diagnostic for each mistake:

| Requirement | Diagnostic |
|---|---|
| The method is `static`. | [IODINE0100](/diagnostics/IODINE0100) |
| It returns `bool`, or `ValueTask<bool>` for an [async rule](/guides/async). | [IODINE0101](/diagnostics/IODINE0101) |
| It has a value parameter. | [IODINE0102](/diagnostics/IODINE0102) |
| It is declared in a static, top-level, non-generic class. | [IODINE0103](/diagnostics/IODINE0103), [IODINE0104](/diagnostics/IODINE0104), [IODINE0105](/diagnostics/IODINE0105) |
| It is `public` or `internal`. | [IODINE0106](/diagnostics/IODINE0106) |
| No parameter is `ref` or `out`. Use `in` for a large struct. | [IODINE0107](/diagnostics/IODINE0107) |

Let `null` pass unless your rule is about presence. That keeps your rule composable with `NotNull()` and `NotEmpty()`, like the built-ins.

### Arguments

Arguments follow the same contract as built-in rules: constants, static members or selectors. A parameter of a delegate type, such as `Func<TElement, TKey>`, accepts a lambda with an expression body that captures nothing; it is emitted as a `static` lambda. This is how `Unique(line => line.Sku)` works.

### Sharing rules between projects

`[Rule]` methods are read from referenced assemblies too, so you can ship a library of rules. Import the library's namespace with `using` where you use them ([IODINE0030](/diagnostics/IODINE0030) reports a rule it can't find).

The built-in catalog is written the same way, so your rules and the built-ins behave identically.

## `Must`

For a one-off check, use `Must` with a lambda or a method group.

### Lambdas

A lambda's body is inlined into the generated code. No delegate is created or called:

```csharp
r.RuleFor(x => x.Quantity).Must(q => q % 2 == 0).WithMessage("{DisplayName} must be even.");
```

A chain `Must` can also take the whole instance as a first parameter:

```csharp
r.RuleFor(x => x.Discount).Must((order, discount) => discount <= order.Total);
```

The lambda may use its parameters, constants, static members and, in an instance `Rules` method, validator members and primary constructor parameters. Capturing `r` or a block parameter is [IODINE0041](/diagnostics/IODINE0041). The body must be an expression, not a block ([IODINE0040](/diagnostics/IODINE0040)).

### Method groups

A method group becomes a direct call:

```csharp
r.RuleFor(x => x.Sku).Must(SkuRules.IsSku);
r.RuleFor(x => x.Sku).Must(IsKnownPrefix);

private static bool IsKnownPrefix(string? sku) => sku is null || sku.StartsWith("SKU", StringComparison.Ordinal);
```

The method must return `bool` and take `(value)` or `(instance, value)`. A delegate stored in a field isn't accepted ([IODINE0042](/diagnostics/IODINE0042)).

For an instance method on your validator, declare `Rules` without `static`. See [dependency injection](/guides/dependency-injection).

### Codes and messages for `Must`

A `Must` check has the code `Must` and the message `{DisplayName} is invalid.` Change them with `WithCode` and `WithMessage`:

```csharp
r.RuleFor(x => x.Total).Must(t => t % 2 == 0).WithCode("Even").WithMessage("{DisplayName} must be even.");
```

## Object-level checks

`r.Must(...)` takes the whole instance and reports at the root path:

```csharp
r.Must(x => x.Start <= x.End).WithMessage("The start date must not be after the end date.");
```

Like every object-level rule, it is [skipped when a property already has an error](/guides/conditions#object-level-rules-are-skipped-on-invalid-properties). Object-level checks are synchronous ([IODINE0117](/diagnostics/IODINE0117)).

## Choosing between them

- Use a `[Rule]` method when you'll use the check more than once, when it takes arguments, or when you want its own code and message everywhere.
- Use `Must` with a lambda for a short, local check.
- Use `Must` with a method group when the check is longer but belongs to one validator.

## Related decision records

- [0002: Custom checks without delegates](/adr/0002-custom-checks-without-delegates)
- [0017: Rule methods and the built-in catalog](/adr/0017-rule-methods-and-builtin-catalog)
