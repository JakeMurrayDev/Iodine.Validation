# Testing

`Iodine.Validation.Testing` adds assertions for validators and results that work with xUnit, NUnit, MSTest, TUnit or any other test framework.

## Install

The package is coming to NuGet. Once published, add it to your test project:

```bash
dotnet add package Iodine.Validation.Testing --prerelease
```

Until then, reference `src/Iodine.Validation.Testing` from your test project.

```csharp
using Iodine.Validation.Testing;
```

A failed assertion throws `ValidationAssertionException`. Its message says what was expected and lists every issue in the result, with path, code, severity, message and attempted value, so you rarely need a debugger.

## Accept and reject

```csharp
[Fact]
public void A_complete_order_is_accepted()
{
    Validated<Order> validated = OrderValidator.Instance.ShouldAccept(ValidOrder());
}

[Fact]
public void An_order_without_lines_is_rejected()
{
    OrderValidator.Instance
        .ShouldReject(ValidOrder() with { Lines = [] })
        .ShouldHaveError("Lines", "MinCount");
}
```

- `ShouldAccept` asserts there's no error and returns the `Validated<T>` proof.
- `ShouldReject` asserts there's at least one error and returns the result for more assertions.

For async validators, use `ShouldAcceptAsync` and `ShouldRejectAsync`, which take an optional `CancellationToken`:

```csharp
ValidationResult result = await SignupValidator.Instance.ShouldRejectAsync(signup, cancellationToken);
result.ShouldHaveError("Email", "EmailIsFree");
```

## Assertions on results

| Assertion | Passes when |
|---|---|
| `ShouldHaveErrors()` | The result has at least one error. |
| `ShouldNotHaveErrors()` | The result has no errors. Warnings and info are allowed. |
| `ShouldNotHaveIssues()` | The result has no issues of any severity. |
| `ShouldHaveError(path, code?)` | An error is at the path, with the code if given. |
| `ShouldHaveWarning(path, code?)` | A warning is at the path. |
| `ShouldHaveInfo(path, code?)` | An info issue is at the path. |
| `ShouldHaveIssue(path, code?)` | An issue of any severity is at the path. |
| `ShouldNotHaveError(path, code?)` | No error is at the path. |
| `ShouldNotHaveWarning(path, code?)` | No warning is at the path. |
| `ShouldNotHaveIssue(path, code?)` | No issue of any severity is at the path. |
| `ShouldNotHaveErrorsUnder(prefix)` | No error is at the path or anywhere below it. |

The negative assertions return the result, so you can chain them:

```csharp
result.ShouldNotHaveErrors().ShouldNotHaveError("Email").ShouldNotHaveErrorsUnder("Shipping");
```

## Paths and wildcards

Paths are matched exactly, such as `Lines[2].Sku`. The root is `""`. The segment `[*]` matches any one index or key:

```csharp
result.ShouldHaveError("Lines[*].Sku", "NotEmpty");
result.ShouldNotHaveErrorsUnder("Lines[*]");
```

`ShouldNotHaveErrorsUnder("Lines")` covers `Lines[0].Sku` but not `LinesTotal`.

You can pass the generated [`Paths`](/guides/paths) constants instead of literals:

```csharp
result.ShouldHaveError(OrderValidator.Paths.Customer, "NotEmpty");
```

## Narrowing matched issues

`ShouldHaveError`, `ShouldHaveWarning`, `ShouldHaveInfo` and `ShouldHaveIssue` return an `IssueAssertion`. Each method on it keeps only the issues that match and fails if none are left:

```csharp
result.ShouldHaveError("Customer")
      .WithCode("NotEmpty")
      .WithMessage("Customer name must not be empty.")
      .WithDisplayName("Customer name");

result.ShouldHaveError("Email").WithAttemptedValue("nope");
result.ShouldHaveError("Note").WithArgument("MaxLength", 200);
result.ShouldHaveIssue("Password").WithSeverity(Severity.Warning);
result.ShouldHaveError("Total").WithMessageContaining("10000");
```

| Method | Keeps issues whose |
|---|---|
| `WithCode(code)` | code matches. |
| `WithSeverity(severity)` | severity matches. |
| `WithMessage(expected, formatter?, culture?)` | whole formatted message matches. |
| `WithMessageContaining(text, formatter?, culture?)` | formatted message contains the text. |
| `WithAttemptedValue(value)` | attempted value is equal, by `object.Equals`. |
| `WithDisplayName(name)` | display name matches. |
| `WithArgument(name, value)` | rule has an argument with that name and value. |

Messages are formatted with the invariant culture unless you pass a formatter or culture, which lets you test localized templates:

```csharp
var german = new DictionaryMessageFormatter(new Dictionary<string, string>
{
    ["NotEmpty_Error"] = "{DisplayName} ist erforderlich.",
});

result.ShouldHaveError("Customer", "NotEmpty")
      .WithMessage("Customer name ist erforderlich.", german, CultureInfo.GetCultureInfo("de-DE"));
```

Finish an `IssueAssertion` with:

| Member | Does |
|---|---|
| `Single()` | Asserts exactly one issue matched and returns it. |
| `Only()` | Asserts the result has no other issues and returns the result. |
| `Matches` | The matching issues, for your own assertions. |
| `And` | The result, to continue with other assertions. |

```csharp
ValidationError error = result.ShouldHaveError("Email", "EmailAddress").Single();

result.ShouldHaveError("Customer").Only();
```

## Testing without the package

Results are plain structs, so you can also assert with any assertion library:

```csharp
ValidationResult result = OrderValidator.Instance.Validate(order);

Assert.False(result.IsValid);
Assert.True(result.HasErrors(OrderValidator.Paths.Customer));
```

Async validators report errors from synchronous chains before errors from async chains, whatever the declaration order. Compare paths, not positions, when an async validator reports several issues. See [Async validation](/guides/async).

## Related decision records

- [0022: Project layout and conventions](/adr/0022-project-layout-and-conventions)
