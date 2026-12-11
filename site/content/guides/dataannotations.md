# DataAnnotations

`r.IncludeDataAnnotations()` reads the `System.ComponentModel.DataAnnotations` attributes on your model at compile time and turns them into ordinary Iodine rules.

## Why

Models shared with MVC, EF Core or Blazor often carry `[Required]`, `[StringLength]` and friends already. Lowering lets you validate them with Iodine in one line, without reflection, `ValidationContext` or attribute instances at run time. It is also a gradual migration path: keep the attributes and add fluent rules next to them.

## Usage

```csharp
using System.ComponentModel.DataAnnotations;

public sealed record Signup(
    [Required, StringLength(20), Display(Name = "User name")] string UserName,
    [Required, EmailAddress] string Email,
    [Range(18, 120)] int Age,
    [RegularExpression("[A-Z]{3}")] string? Currency,
    List<SignupLine> Lines);

[Validator]
public sealed partial class SignupValidator : Validator<Signup>
{
    static void Rules(RuleSet<Signup> r)
    {
        r.IncludeDataAnnotations();
        r.RuleFor(x => x.Lines).Unique(line => line.Sku);
    }
}
```

An invalid signup reports `UserName` (`NotEmpty`), `Email` (`EmailAddress`), `Age` (`InclusiveBetween`), `Currency` (`Matches`) and `Lines` (`Unique`).

`IncludeDataAnnotations()` is replaced by one rule chain per annotated member, at the position of the call, as if you had written those chains there. You can call it inside `When`, `Unless` or `RuleSet` blocks to apply their condition or set to the lowered rules.

## What is read

- Public instance properties with a public getter, on the type and its base types, base types first, in declaration order.
- For records, attributes on positional parameters too, so `record Person([Required] string Name)` works without `[property: ...]`.

## Mapping

| Attribute | Lowered to |
|---|---|
| `[Required]` | `NotEmpty` for strings (`NotNull` with `AllowEmptyStrings = true`), `NotNull` for other nullable types, nothing for non-nullable value types. |
| `[StringLength(max, MinimumLength = min)]` | `Length(min, max)` or `MaximumLength(max)`. |
| `[MinLength]`, `[MaxLength]` | `MinimumLength`/`MaximumLength` on strings, `MinCount`/`MaxCount` on collections. |
| `[Length(min, max)]` | `Length` on strings, `Count` on collections. |
| `[EmailAddress]`, `[Url]`, `[Phone]`, `[Base64String]`, `[CreditCard]` | The built-in rule of the same name. |
| `[RegularExpression]` | `Matches`, with a `static readonly Regex` built once per validator. |
| `[Range]` | `InclusiveBetween`, `ExclusiveBetween`, or a pair of comparisons when only one bound is exclusive. |
| `[AllowedValues]`, `[DeniedValues]` | `In`, `NotIn`. |
| `[Compare(nameof(Other))]` | `Equal(x => x.Other)`. |
| `[EnumDataType(typeof(E))]` | `IsInEnum`, when the member's type is `E` or `E?`. |

Within a member, `[Required]` runs first, then the other attributes in declaration order, and the chain stops at the first failure.

## Messages and display names

- `[Display(Name = ...)]`, or else `[DisplayName(...)]`, sets the display name.
- `ErrorMessage` becomes the rule's template. `{0}` becomes `{DisplayName}`, and other numbered placeholders become the lowered rule's named arguments, such as `{1}` of `[StringLength]` becoming `{Max}`. A placeholder with no equivalent is kept and reported ([IODINE0144](/diagnostics/IODINE0144)).
- `ErrorMessageResourceName` becomes the rule's first localization key, so an `IValidationMessageFormatter` can serve your existing translations. `ErrorMessageResourceType` isn't read.
- Codes are the built-in rule codes (`Length`, `InclusiveBetween`), so lowered and fluent rules share localization keys.

## Where behavior differs from DataAnnotations

- **One error per member.** DataAnnotations reports every failing attribute once `[Required]` passes. Iodine stops at the first failure in the chain.
- **`[RegularExpression]`** is anchored, so the whole string must match. An empty string passes. It uses the regex interpreter with the attribute's timeout (2 seconds by default). For the fastest matching, write `.Matches(MyRegex())` with your own `[GeneratedRegex]`. An invalid pattern is reported at compile time ([IODINE0142](/diagnostics/IODINE0142)) and isn't lowered.
- **`[Range]`** bounds are converted to the member's type at compile time. String bounds are parsed with the invariant culture.
- **`[Url]`** requires an absolute `http` or `https` URL. DataAnnotations also accepts `ftp://`.
- **`[AllowedValues]`** lets `null` pass, like every built-in rule. Add `[Required]` to reject it.

## What isn't lowered

These produce **warnings** on the `IncludeDataAnnotations()` call, because the attributes still mean something to other frameworks:

- custom `ValidationAttribute` subclasses and built-in attributes not in the table ([IODINE0140](/diagnostics/IODINE0140));
- validation attributes on the type itself ([IODINE0140](/diagnostics/IODINE0140));
- `IValidatableObject` ([IODINE0141](/diagnostics/IODINE0141)).

Write those checks as [`Must`](/guides/custom-rules) or a `[Rule]` method. A supported attribute that doesn't fit its member is [IODINE0142](/diagnostics/IODINE0142), and a call that finds nothing to lower is [IODINE0143](/diagnostics/IODINE0143).

There is no runtime bridge for custom attributes; it would bring back reflection and allocations.

## Related decision records

- [0013: Opt-in DataAnnotations lowering](/adr/0013-dataannotations-lowering)
- [0029: DataAnnotations lowering in detail](/adr/0029-dataannotations-lowering-details-and-key-selectors)
- [0034: CreditCard and IsEnumName rules](/adr/0034-creditcard-and-isenumname-rules)
