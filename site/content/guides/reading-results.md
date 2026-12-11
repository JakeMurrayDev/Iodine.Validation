# Reading results

A validation returns a `ValidationResult`, a struct that holds a list of issues, each with a path, a rule, a severity and an optional attempted value.

## `ValidationResult`

```csharp
ValidationResult result = OrderValidator.Instance.Validate(order);

bool valid = result.IsValid;                      // no issue of Severity.Error
ReadOnlySpan<ValidationError> issues = result.Errors;   // every issue, of every severity
```

- `IsValid` is `true` when there is no **error**. A valid result can still hold warnings and info issues.
- `Errors` lists every issue in the order it was found, whatever its severity. Check `error.Severity` to tell them apart.
- `default(ValidationResult)` is a valid result with no issues.

A result with no issues allocates nothing.

## `ValidationError`

Each issue is a `ValidationError` struct:

| Member | Meaning |
|---|---|
| `Path` | Where the issue is, such as `Lines[2].Sku`. The root is `""`. |
| `Code` | The rule's code, such as `NotEmpty`. |
| `Severity` | `Error`, `Warning` or `Info`. |
| `Rule` | The `RuleDescriptor`: code, display name, property name, template, arguments and localization keys. |
| `AttemptedValue` | The failing value, if you opted in with `IncludeValue()`. Otherwise `null`. |
| `FormatMessage(formatter?, culture?)` | Formats the message. Repeat calls usually reuse a cached message; see [Formatting messages](/guides/messages-and-severity#formatting-messages). |
| `TryFormatMessage(span, out written, formatter?, culture?)` | Formats into your buffer without allocating. |

See [Messages and severity](/guides/messages-and-severity) for templates and localization.

## Looking issues up by path

Three methods find issues at an exact path. None of them allocates:

```csharp
// the first issue at the path, in report order
if (result.TryGetFirst(OrderValidator.Paths.Customer, out ValidationError error))
{
    customerMessage = error.FormatMessage();
}

// whether any issue is at the path
bool emailHasIssues = result.HasErrors(OrderValidator.Paths.Email);

// every issue at the path
foreach (ref readonly ValidationError issue in result.ErrorsFor(OrderValidator.Paths.LinesAt(0, OrderLineValidator.Paths.Sku)))
{
    Console.WriteLine(issue.FormatMessage());
}
```

Like `Errors`, these count issues of **every severity**. `HasErrors` is named after the `Errors` span it searches, so it returns `true` for a path with only a warning. Check `error.Severity == Severity.Error` when you need blocking errors only.

Paths are compared ordinally. Use the generated [`Paths`](/guides/paths) constants instead of string literals so a rename can't break a lookup.

## Shaping results

These methods build new collections, so they allocate:

| Method | Returns |
|---|---|
| `ForPath(path)` | A `ValidationError[]` of the issues at an exact path. |
| `ForPathPrefix(prefix)` | A `ValidationError[]` of the issues at or under a path, such as everything under `Lines[2]`. |
| `ToDictionary(formatter?, culture?)` | A `Dictionary<string, string[]>` of formatted messages by path, the shape of `ValidationProblemDetails.Errors`. |
| `ToTree()` | An `ErrorNode` tree: `Lines[2].Sku` becomes `Lines` → `[2]` → `Sku`. Each node has `Name`, `Path`, `Errors` and `Children`. |

All of them include every severity. The ASP.NET Core `ToProblem()` method reports only errors by default; see [ASP.NET Core](/guides/aspnetcore).

## Pattern matching on .NET 11

On .NET 11, `ValidationResult` is a union of `Valid` and `Invalid`. A `switch` over it is exhaustive and doesn't box:

```csharp
string summary = result switch
{
    Valid v => $"OK with {v.Warnings.Length} warning(s)",
    Invalid i => $"{i.Errors.Length} issue(s)",
};
```

`Valid.Warnings` holds the non-error issues. `Invalid.Errors` holds every issue, including warnings. On .NET 10 the result is a plain struct with the same `IsValid` and `Errors` members.

## `Validated<T>`: a proof of validation

`TryValidate` returns a `Validated<T>` when the value is valid. It's a struct that only a validator can create, so a method that takes one can only be called with validated input:

```csharp
if (!CreateUserValidator.Instance.TryValidate(command, out Validated<CreateUser> valid, out ValidationResult result))
{
    return result.ToProblem();   // from Iodine.Validation.AspNetCore
}

await handler.Handle(valid);

// elsewhere
public Task Handle(Validated<CreateUser> command) => Save(command.Value);
```

Async validators return a `ValidationResult<T>` from `TryValidateAsync`; call `TryGetValidated(out Validated<T>)` on it. `ValidationResult<T>` also has `Result`, `IsValid`, `Errors`, `TryGetFirst`, `HasErrors` and `ErrorsFor`.

The proof is only as strong as the type's immutability. If `T` has public setters, the value can change after validation, and the generator reports an informational diagnostic ([IODINE0007](/diagnostics/IODINE0007)). Records with `init` properties work well.

## Equality

`ValidationResult`, `ValidationResult<T>`, `ValidationError`, `Valid`, `Validated<T>` and `RuleArg` implement `IEquatable<T>` and `==`. Comparing them allocates nothing.

| Type | Equal when |
|---|---|
| `ValidationResult` | Both have no issues, or both hold the same issues instance. |
| `ValidationError` | Same path, same rule descriptor instance, and equal attempted values. |
| `Validated<T>` | The values are equal. |

Results compare by the identity of their issues, not their contents. Two valid results are always equal, which makes "re-render only if the result changed" cheap in a UI. Two separate failed validations are usually not equal, even with the same issues.

## Related decision records

- [0004: ValidationResult as a struct and union](/adr/0004-validation-result-struct-and-union)
- [0015: The Validated proof type](/adr/0015-validated-proof-type)
- [0036: Equality on public structs](/adr/0036-equality-on-public-structs)
- [0038: Allocation-free lookups by path](/adr/0038-allocation-free-path-lookups)
