# Built-in rules

The built-in catalog covers presence, comparisons, strings, enumerations, numbers, sets and collections, and every rule in it is an ordinary `[Rule]` method.

Each rule below is a builder method you chain after `RuleFor` or `RuleForEach`. The error code is the rule's name, such as `MaximumLength`. The default message is shown with its placeholders; see [Messages and severity](/guides/messages-and-severity) to change it.

A `null` value **passes** every rule except `NotNull`, `NotEmpty`, `Equal` and `NotEqual`. Add `NotNull()` or `NotEmpty()` first when a value is required.

## Presence

| Rule | Checks | Default message |
|---|---|---|
| `NotNull()` | The value isn't `null`. | `{DisplayName} must not be null.` |
| `Null()` | The value is `null`. | `{DisplayName} must be null.` |
| `NotEmpty()` | Strings: not `null`, empty or white space. Collections: not `null` and has an element. Other values: not `null` and not the default value of the type. | `{DisplayName} must not be empty.` |
| `Empty()` | The opposite of `NotEmpty`: `null`, empty, white space, no elements, or the default value. | `{DisplayName} must be empty.` |

`NotNull` and `NotEmpty` are the rules that fail on `null`. `Null` and `Empty` pass on it.

```csharp
r.RuleFor(x => x.Customer).NotEmpty();
r.RuleFor(x => x.Shipping).NotNull().SetValidator<AddressValidator>();
r.RuleFor(x => x.Id).Empty();   // for example, in a "create" rule set
```

## Comparison

Each comparison takes either a constant (or static member) or a selector for another member of the same object. The ordering rules are generic over `IComparable<T>` and don't box. `Equal` and `NotEqual` use the default equality comparer, which is ordinal for strings.

| Rule | Checks | Default message |
|---|---|---|
| `Equal(value)` | Equal to the value. | `{DisplayName} must be equal to {ComparisonValue}.` |
| `NotEqual(value)` | Not equal to the value. | `{DisplayName} must not be equal to {ComparisonValue}.` |
| `LessThan(value)` | Less than the value. | `{DisplayName} must be less than {ComparisonValue}.` |
| `LessThanOrEqual(value)` | Less than or equal to the value. | `{DisplayName} must be less than or equal to {ComparisonValue}.` |
| `GreaterThan(value)` | Greater than the value. | `{DisplayName} must be greater than {ComparisonValue}.` |
| `GreaterThanOrEqual(value)` | Greater than or equal to the value. | `{DisplayName} must be greater than or equal to {ComparisonValue}.` |
| `InclusiveBetween(from, to)` | Between the bounds, including both. | `{DisplayName} must be between {From} and {To}.` |
| `ExclusiveBetween(from, to)` | Between the bounds, excluding both. | `{DisplayName} must be between {From} and {To} (exclusive).` |

For the ordering rules (`LessThan` through `ExclusiveBetween`), a `null` value passes on a nullable type such as `int?`, and when both sides are nullable members the rule passes if either is `null`. `Equal` and `NotEqual` compare `null` like any other value: `null` is not equal to `"abc"`, and `null` equals `null`.

```csharp
r.RuleFor(x => x.Quantity).GreaterThan(0);
r.RuleFor(x => x.Discount).InclusiveBetween(0m, 0.5m);
r.RuleFor(x => x.End).GreaterThan(x => x.Start);
r.RuleFor(x => x.ConfirmPassword).Equal(x => x.Password);
```

When the comparison value is a selector, `{ComparisonValue}` and `{ComparisonName}` hold the other member's name, so the message reads "End must be greater than Start."

## Strings

| Rule | Checks | Default message |
|---|---|---|
| `Length(min, max)` | Between `min` and `max` characters, inclusive. | `{DisplayName} must be between {Min} and {Max} characters.` |
| `MinimumLength(min)` | At least `min` characters. | `{DisplayName} must be at least {MinLength} characters.` |
| `MaximumLength(max)` | At most `max` characters. | `{DisplayName} must be {MaxLength} characters or fewer.` |
| `Matches(regex)` | Matches a regular expression. | `{DisplayName} is not in the correct format.` |
| `EmailAddress()` | Contains exactly one `@`, not at either end. | `{DisplayName} is not a valid email address.` |
| `Url()` | An absolute `http` or `https` URL. | `{DisplayName} must be an absolute HTTP or HTTPS URL.` |
| `StartsWith(prefix)` | Starts with the prefix, ordinal. | `{DisplayName} must start with '{Prefix}'.` |
| `EndsWith(suffix)` | Ends with the suffix, ordinal. | `{DisplayName} must end with '{Suffix}'.` |
| `Contains(substring)` | Contains the substring, ordinal. | `{DisplayName} must contain '{Substring}'.` |
| `Phone()` | The same check as DataAnnotations' `PhoneAttribute`. | `{DisplayName} is not a valid phone number.` |
| `CreditCard()` | Digits (spaces and hyphens ignored) that pass the Luhn checksum, as `CreditCardAttribute` does. An empty string passes. | `{DisplayName} is not a valid credit card number.` |
| `Base64String()` | Valid Base64 text, white space ignored. | `{DisplayName} is not valid Base64 text.` |

`Matches` takes a static `Regex`, typically a `[GeneratedRegex]` method on the validator:

```csharp
[Validator]
public sealed partial class AddressValidator : Validator<Address>
{
    static void Rules(RuleSet<Address> r) => r.RuleFor(x => x.PostCode).Matches(PostCode());

    [GeneratedRegex("^[0-9]{5}$")]
    private static partial Regex PostCode();
}
```

`EmailAddress` matches FluentValidation's default email check and ASP.NET Core's `EmailAddressAttribute`. It doesn't prove the address exists. `Url` is the one string rule that allocates on valid input, because it parses a `Uri`.

## Enumerations

| Rule | Checks | Default message |
|---|---|---|
| `IsInEnum()` | An enumeration value is a named value. On a `[Flags]` enumeration, any combination of named flags passes. | `{DisplayName} has a value that is not in the enumeration.` |
| `IsEnumName(typeof(TEnum))` | A string is the name of a value of `TEnum`, case-sensitive. | `{DisplayName} is not a name in the enumeration.` |
| `IsEnumName(typeof(TEnum), caseSensitive)` | The same, with the case sensitivity you choose (a constant). | `{DisplayName} is not a name in the enumeration.` |

`IsInEnum` is emitted as a switch or range check. `IsEnumName` rejects numeric text, comma-separated flags and surrounding white space. Its argument must be `typeof` an enumeration ([IODINE0032](/diagnostics/IODINE0032)).

```csharp
r.RuleFor(x => x.Status).IsInEnum();
r.RuleFor(x => x.PlanName).IsEnumName(typeof(Plan), false);
```

## Numbers

| Rule | Checks | Default message |
|---|---|---|
| `PrecisionScale(precision, scale, ignoreTrailingZeros)` | A `decimal` fits SQL `decimal(precision, scale)`. | `{DisplayName} must not have more than {Precision} digits in total, with at most {Scale} decimals.` |

The scale of a `decimal` includes trailing zeros (`1.50m` has two decimals) unless `ignoreTrailingZeros` is `true`.

```csharp
r.RuleFor(x => x.UnitPrice).PrecisionScale(10, 2, true);
```

## Sets of values

| Rule | Checks | Default message |
|---|---|---|
| `In(values...)` | Equal to one of the listed values. | `{DisplayName} must be one of the allowed values.` |
| `NotIn(values...)` | Not equal to any of the listed values. | `{DisplayName} must not be one of the disallowed values.` |

```csharp
r.RuleFor(x => x.Currency).In("USD", "EUR", "GBP");
```

## Collections

These apply to a collection member with `RuleFor`. To validate each element, use [`RuleForEach`](/guides/collections-and-nesting).

| Rule | Checks | Default message |
|---|---|---|
| `MinCount(min)` | At least `min` elements. | `{DisplayName} must contain at least {Min} items.` |
| `MaxCount(max)` | At most `max` elements. | `{DisplayName} must contain at most {Max} items.` |
| `Count(min, max)` | Between `min` and `max` elements, inclusive. | `{DisplayName} must contain between {Min} and {Max} items.` |
| `Unique()` | No two elements are equal. | `{DisplayName} must not contain duplicate items.` |
| `Unique(keySelector)` | No two elements have equal keys. | `{DisplayName} must not contain items with duplicate keys.` |

`NotEmpty()` and `Empty()` also work on collections. Counts are read without enumerating when the collection exposes one.

```csharp
r.RuleFor(x => x.Lines).MinCount(1).Unique(line => line.Sku);
```

`Unique` compares up to 32 elements pairwise without allocating. Larger collections use a `HashSet<T>`, which allocates. The key selector must be a lambda with an expression body that captures nothing; it is emitted as a `static` lambda, so its delegate is created once per process.

## Calling rules directly

The checks live in static classes you can call from your own code: `PresenceRules`, `ComparisonRules`, `StringRules`, `EnumRules`, `NumberRules`, `SetRules` and `CollectionRules`. For example, `StringRules.EmailAddress("a@b")` returns `true`.

To add your own rules to this list, see [Custom rules](/guides/custom-rules).
