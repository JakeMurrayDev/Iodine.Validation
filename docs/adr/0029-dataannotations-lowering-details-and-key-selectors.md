# 0029. DataAnnotations lowering in detail; key-selector rule arguments

- Status: Accepted
- Date: 2026-12-06
- Supersedes: ADR 0013, as to `[RegularExpression]` being emitted via `[GeneratedRegex]`
- Amends: ADR 0016 (rule arguments) and ADR 0017 (v1 catalog)

## Context

ADR 0013 decided that `r.IncludeDataAnnotations()` lowers DataAnnotations attributes to built-in rules at compile time. Implementing it raised questions the ADR leaves open: which members are read, where the lowered rules go relative to explicit rules, how DataAnnotations semantics that differ from the catalog are handled, and how messages and localization carry over. One decision of ADR 0013 can't be implemented: a source generator doesn't see the output of other generators, so a `[GeneratedRegex]` method that Iodine emits is never implemented by the regex generator.

ADR 0017 lists `Unique(selector)`. A key selector such as `x => x.Sku` is a lambda over the *element*, not a selector over the validated type, so it isn't one of the rule arguments ADR 0016 allows.

## Decision

### Opt-in and merge order

1. `r.IncludeDataAnnotations()` is a statement of the Rules contract. It is replaced by one rule chain per annotated member, **at the position of the call**, as if the chains had been written there. Explicit `RuleFor` chains before or after it run in their own positions; a member can have both. The call is allowed inside `When`/`Unless`/`RuleSet` blocks, whose condition or set then applies to the lowered rules.
2. The members read are the public instance properties with a public getter of `T` and its base types, base types first, in declaration order. An override contributes the attributes of the properties it overrides. For a record, the attributes of the positional constructor parameter of the same name and type are read too, so `record Person([Required] string Name)` works without `[property: ...]`.
3. Within a chain `[Required]` runs first, then the other attributes in declaration order. The chain stops at its first failure (ADR 0008). DataAnnotations reports every failing attribute of a property once `[Required]` passes; Iodine reports the first.

### Mapping

| Attribute | Lowered to | Notes |
|---|---|---|
| `[Required]` | `NotEmpty` (string), `NotNull` (other reference or nullable types), nothing (non-nullable value types) | `AllowEmptyStrings = true` lowers a string to `NotNull`. |
| `[StringLength(max, MinimumLength = min)]` | `Length(min, max)` or `MaximumLength(max)` | Strings only. |
| `[MinLength]`, `[MaxLength]` | `MinimumLength`/`MaximumLength` (string), `MinCount`/`MaxCount` (collection) | `[MaxLength]` without a length adds no rule. |
| `[Length(min, max)]` | `Length` (string), `Count` (collection) | |
| `[EmailAddress]`, `[Url]`, `[Phone]`, `[Base64String]` | `EmailAddress`, `Url`, `Phone`, `Base64String` | Strings only. |
| `[RegularExpression]` | `Matches` with a `static readonly Regex` | See below. |
| `[Range]` | `InclusiveBetween`, `ExclusiveBetween`, or `GreaterThan[OrEqual]` + `LessThan[OrEqual]` when only one bound is exclusive | See below. |
| `[AllowedValues]`, `[DeniedValues]` | `In`, `NotIn` | Values must have the member's type. |
| `[Compare(nameof(Other))]` | `Equal(x => x.Other)` | Same type required. |
| `[EnumDataType(typeof(E))]` | `IsInEnum` | Only when the member's type is `E` or `E?`. |

`Phone` and `Base64String` join the v1 catalog of ADR 0017 as ordinary `[Rule]` methods, with the same checks as `PhoneAttribute` and `Base64StringAttribute`, and no allocation.

### Semantics that differ from DataAnnotations

- **`[RegularExpression]`** emits `private static readonly Regex __argN = new Regex(@"\A(?:pattern)\z", RegexOptions.None, TimeSpan.FromMilliseconds(timeout))`, where the timeout is `MatchTimeoutInMilliseconds` (default 2000, as in DataAnnotations). The regex is built once per validator type and interpreted; `IsMatch` on a span doesn't allocate. The pattern is checked at compile time, and an invalid pattern is IODINE0142, not a type initializer exception. An empty string passes, as in DataAnnotations. Anchoring accepts a string if *any* match covers all of it; DataAnnotations requires the first match to cover it, which differs only for alternations such as `a|ab`.
- **`[Range]`** bounds are converted to the member's type at compile time and must keep their value (IODINE0142 otherwise). String bounds (`[Range(typeof(T), "min", "max")]`) are parsed with the invariant culture, whatever `ParseLimitsInInvariantCulture` says; `T` must be the member's type. Numeric bounds become literals; `DateTime`, `DateTimeOffset`, `DateOnly`, `TimeOnly` and `TimeSpan` bounds become static fields parsed once. An inclusive bound outside the member type's range, such as `double.MaxValue` for a `decimal`, is saturated to the type's limit, which accepts the same values.
- **`[Url]`** lowers to the catalog's `Url`, which requires an absolute `http` or `https` URL; DataAnnotations also accepts `ftp://` and doesn't parse the rest.
- **`[AllowedValues]`** lets `null` pass, like every catalog rule; DataAnnotations rejects `null` unless it is listed. Add `[Required]` to reject it. `[DeniedValues(null)]` is IODINE0142 for the same reason.

### Messages, display names and localization

- `[Display(Name = ...)]`, or else `[DisplayName(...)]`, sets the display name of the member's rules.
- `ErrorMessage` becomes the rule's message template. `{0}` becomes `{DisplayName}`, and the attribute's other numbered placeholders become the lowered rule's named arguments (`{1}` of `[StringLength]` is `{Max}`, of `[Range]` is `{From}`, of `[Compare]` is the other member's display name). Format specifiers are dropped, `{{`/`}}` unescaped, and an undefined placeholder is kept and reported (IODINE0144).
- `ErrorMessageResourceName` becomes the **first localization key** of the rule, ahead of the usual `Type_Member_Code_Error` keys, so an `IValidationMessageFormatter` can supply the existing translations. `ErrorMessageResourceType` isn't read: messages are looked up by key through the formatter, not through a resource class.
- Codes are the catalog rule's codes (`Length`, `InclusiveBetween`, ...), so lowered and fluent rules share localization keys.

### What isn't lowered

Custom `ValidationAttribute` subclasses, built-in attributes outside the table, validation attributes on the type itself (IODINE0140) and `IValidatableObject` (IODINE0141) are reported as **warnings** on the `IncludeDataAnnotations()` call, not errors: the attributes are still meaningful to other frameworks that read them. A supported attribute that doesn't fit its member is IODINE0142; a call that finds nothing to lower is IODINE0143.

### Key-selector rule arguments

A rule parameter of a **delegate type** accepts a capture-free lambda with an expression body. The generator emits it as a `static` lambda, for example `CollectionRules.Unique(__value, static __key => (__key.Sku))`. The C# compiler caches a static lambda in a static field, so the delegate is allocated once per process and never per call; ADR 0002's "no delegates allocated" holds per validation. A lambda that captures a variable is IODINE0041; any other argument (a method group, a field holding a delegate) is IODINE0031. The rule argument is named after the parameter (`{KeySelector}`) and holds the lambda's text.

`CollectionRules.Unique<TElement, TKey>(IEnumerable<TElement>?, Func<TElement, TKey>)` buffers the keys of up to 32 elements in an array rented from `ArrayPool<TKey>.Shared` and compares them pairwise, reading arrays, lists and indexable collections without enumerating them, so the valid path doesn't allocate. Larger collections use a `HashSet<TKey>`, as `Unique` does.

## Alternatives considered

- **Emit `[GeneratedRegex]` anyway** — the regex generator never sees it; the partial method would stay unimplemented.
- **Require users to declare a `[GeneratedRegex]` method for each `[RegularExpression]`** — defeats an easy migration path.
- **Run DataAnnotations' own cascade (all failures per property)** — two cascade semantics in one validator, and more errors on the hot invalid path. Explicit `.Cascade(Continue)` chains remain available.
- **Key selectors as generated `IKeySelector` structs with static abstract members** — avoids the one cached delegate, but special-cases one rule shape in the generator and in user rule packages; the delegate form works for any `[Rule]` with a delegate parameter.
- **Errors instead of warnings for unsupported attributes** — would break builds of models shared with MVC or EF Core that use custom attributes.

## Consequences

- Models annotated for MVC, Blazor or Minimal APIs can be validated by Iodine with one line, without reflection or `ValidationContext`.
- A lowered `[RegularExpression]` uses the regex interpreter, not generated regex code; users who need the fastest matching write `.Matches(MyRegex())` with their own `[GeneratedRegex]`.
- `[Range]` on `DateTime`-like types and `[RegularExpression]` each add a static field built in the validator's static constructor.
