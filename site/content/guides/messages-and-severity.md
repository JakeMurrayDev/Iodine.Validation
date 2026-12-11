# Messages and severity

Every rule has a code, a message template and a severity, all fixed at compile time, and messages are formatted only when you ask for them.

## Codes

The code identifies the rule that failed. It's the rule's name by default (`NotEmpty`, `MaximumLength`), the value of `[Rule(Code = ...)]` for a custom rule, and `Must` for an inline check. Change it with `WithCode`:

```csharp
r.RuleFor(x => x.Total).Must(t => t % 2 == 0).WithCode("Even");
```

Codes are what you match on in code and tests. Messages are for people.

## Message templates

Every rule has a default template, such as `{DisplayName} must be {MaxLength} characters or fewer.` Replace it for one rule with `WithMessage`, right after that rule:

```csharp
r.RuleFor(x => x.Customer).NotEmpty().WithMessage("Tell us who the order is for.");
r.RuleFor(x => x.Note).MaximumLength(200).WithMessage("{DisplayName} is limited to {MaxLength} characters.");
```

Templates can use these placeholders:

| Placeholder | Value |
|---|---|
| `{DisplayName}` | The display name of the member. |
| `{PropertyName}` | The selected member path, such as `Email` or `Email.Value`. |
| `{PropertyValue}` | The failing value. Only when attempted values are captured (see below). |
| `{ComparisonName}` | The other member, for cross-property comparisons. |
| Rule arguments | Each argument by name, such as `{MaxLength}`, `{Min}`, `{From}`, `{ComparisonValue}`. |

A placeholder with no value is left as written. Numbers and other `IFormattable` values are formatted with the culture you pass to `FormatMessage`.

## Display names

The display name defaults to the member name (`Customer`). It comes, in order of preference, from:

1. `WithName("...")` on the chain;
2. `[Display(Name = "...")]` on the member;
3. the last segment of a [`WithPath`](/guides/paths) path;
4. the member name.

```csharp
r.RuleFor(x => x.Customer).NotEmpty().WithName("Customer name");
// "Customer name must not be empty."
```

## Formatting messages

Nothing is formatted during validation. Call `FormatMessage` when you need text:

```csharp
foreach (ValidationError error in result.Errors)
{
    Console.WriteLine($"{error.Path}: {error.FormatMessage()}");
}
```

`FormatMessage(formatter, culture)` takes an optional `IValidationMessageFormatter` and an optional `CultureInfo`. Without a culture, it uses the invariant culture. The ASP.NET Core, Blazor and gRPC integrations pass the current UI culture for you.

Each rule's descriptor keeps the last message formatted from it, so formatting the same message again, on every render for example, allocates nothing. The cached message is reused for the same template:

- A message whose values are all strings, such as `{DisplayName} must not be empty.`, is reused for any culture.
- One that formats a number or another value type is reused only for the same culture instance, and only when that culture is read-only, such as `CultureInfo.InvariantCulture` or one from `CultureInfo.GetCultureInfo`.
- One that reads `{PropertyValue}`, or formats a rule argument of a reference type other than `string`, is formatted each time.

Each rule keeps one message, so alternating templates or cultures replace it.

To format into your own buffer without allocating, use `TryFormatMessage`:

```csharp
Span<char> buffer = stackalloc char[256];
if (error.TryFormatMessage(buffer, out int written))
{
    writer.Write(buffer[..written]);
}
```

It returns `false` when the buffer is too small.

`result.ToDictionary()` formats every issue and groups the messages by path, in the shape of `ValidationProblemDetails.Errors`.

## Localization

An `IValidationMessageFormatter` supplies templates by culture:

```csharp
public interface IValidationMessageFormatter
{
    string? GetTemplate(RuleDescriptor rule, CultureInfo culture);
}
```

Return `null` to fall back to the rule's default template. Each rule has localization keys, most specific first. For `NotEmpty` on `Order.Customer` they are `Order_Customer_NotEmpty_Error`, `Order_NotEmpty_Error` and `NotEmpty_Error`.

That is `{Type}_{Member}_{Code}_Error`, then `{Type}_{Code}_Error`, then `{Code}_Error`, the same convention as Microsoft.Extensions.Validation. Read them from `rule.LocalizationKeys`.

`DictionaryMessageFormatter` is a ready-made formatter for a single language. It tries the keys in order:

```csharp
var formatter = new DictionaryMessageFormatter(new Dictionary<string, string>
{
    ["NotEmpty_Error"] = "{DisplayName} ist erforderlich.",
});

string message = error.FormatMessage(formatter, CultureInfo.GetCultureInfo("de-DE"));
```

For resource files or `IStringLocalizer`, implement the interface over your source:

```csharp
public sealed class LocalizerMessageFormatter(IStringLocalizer<ValidationMessages> localizer) : IValidationMessageFormatter
{
    public string? GetTemplate(RuleDescriptor rule, CultureInfo culture)
    {
        foreach (string key in rule.LocalizationKeys)
        {
            LocalizedString template = localizer[key];
            if (!template.ResourceNotFound)
            {
                return template.Value;
            }
        }

        return null;
    }
}
```

Register it as `IValidationMessageFormatter` in dependency injection, and the ASP.NET Core, Blazor and gRPC integrations use it.

## Severity

Each rule has a severity: `Severity.Error` (the default), `Severity.Warning` or `Severity.Info`. Set it right after the rule:

```csharp
r.RuleFor(x => x.Password).NotEmpty().MinimumLength(8);
r.RuleFor(x => x.Password).MinimumLength(12).WithSeverity(Severity.Warning).WithMessage("Longer passwords are safer.");
```

Only errors make a result invalid. A result with only warnings has `IsValid == true`, and still lists the warnings in `Errors`. Each `ValidationError` carries its `Severity`.

Severity also affects execution:

- `IsValid(in T)` doesn't evaluate warning and info rules at all.
- A failing warning doesn't stop its chain, close the async gate, or cause object-level rules to be skipped. Only errors do.
- `ToProblem()` in ASP.NET Core, the gRPC integration and Blazor's `EditForm` report errors only. ASP.NET Core can include warnings ([`IncludeWarnings`](/guides/aspnetcore)); Blazor passes them to [`OnValidated`](/guides/blazor); gRPC drops them.

## Attempted values

To capture the failing value, add `IncludeValue()` to a chain, or set `IncludeValues = true` on the validator:

```csharp
r.RuleFor(x => x.Email).EmailAddress().WithMessage("'{PropertyValue}' is not an email address.").IncludeValue();
```

The value is captured only on failure and exposed as `ValidationError.AttemptedValue`. Value types are boxed at that point, so capture costs nothing on valid input.

## Related decision records

- [0007: Struct errors and lazy messages](/adr/0007-struct-errors-and-lazy-messages)
- [0009: Severity](/adr/0009-severity)
- [0037: Cached messages and span formatting](/adr/0037-cached-messages-and-span-formatting)
