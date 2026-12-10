# 0039. Generated path constants and `WithPath`

- Status: Accepted
- Date: 2026-12-11
- Extends: ADR 0020 (path format and naming)

## Context

Paths are resolved at compile time under the validator's path naming (ADR 0020), but code that looks issues up still wrote them as strings: `result.HasErrors("homeAddress.postalCode")`. A rename or a naming-policy change broke those strings silently. Form models also often wrap values (`Field<string> Email` with the value in `Email.Value`), and the path then reads `Email.Value` where the form, the API and the user expect `Email`.

## Decision

### `Paths`

Every generated validator has a nested `public static class Paths` with a `const string` for each statically known path of its rule chains, under its path naming:

```csharp
result.TryGetFirst(SignUpValidator.Paths.Email, out ValidationError error);
SignUpValidator.Paths.HomeAddress_PostalCode            // "homeAddress.postalCode" under CamelCase
```

- **Names** join the C# member names of the selector with `_` (`x => x.Home.City` → `Home_City`); a `WithPath` path is turned into an identifier word by word (`"profile.displayName"` → `Profile_DisplayName`). Values follow the validator's path naming, so the constant changes with the naming and the name doesn't.
- **Collections**: `RuleForEach` adds the collection constant and two helpers, `LinesAt(int index)` and `LinesAt(int index, string path)`; dictionaries get `ByCodeAt<TKey>(TKey key)` and `ByCodeAt<TKey>(TKey key, string path)`. They build the path with `ValidationPath`, the same code generated validators use, so `Paths.LinesAt(1, LineValidator.Paths.Sku)` equals the reported `lines[1].sku`. They allocate the path; the constants don't.
- **Nested validators** aren't flattened into the parent: their paths are in their own `Paths`, joined with `.` (`Paths.Home + "." + AddressValidator.Paths.City`) or with an `At` helper. Flattening would tie the parent's generated code to the child's rules, which may sit in another assembly (ADR 0024).
- **`Case` blocks** on a member add `Member_CaseMember` constants (`Pet_Barks`). Case blocks on the root add plain names.
- **Left out**: the root path (`""`), `Include`d rules (their own validator's `Paths` has them), object-level rules, and `Case` rules under `RuleForEach` (use the element helper).
- **Collisions** are resolved by suffixing `_2`, `_3`, … in declaration order; identical name-and-path pairs are emitted once; `Paths` itself is reserved; keywords are escaped (`@class`).
- The class is always emitted, empty when there are no member rules, so code can refer to it unconditionally.
- No reflection: constants and helpers are plain generated code, safe for trimming and NativeAOT.

### `WithPath`

`IRuleBuilder<T, TProperty>.WithPath(string path)` sets the path of a chain:

```csharp
r.RuleFor(x => x.Email.Value).NotEmpty().EmailAddress().WithPath("Email");
```

- **The argument must be a compile-time constant**; anything else is IODINE0044 and the member path is kept.
- **The path is used verbatim**: path naming isn't applied. A `WithPath` value is what the caller wants to see, often a name that matches a form field or a wire name; applying `CamelCase` to it would make `WithPath("Email")` report `email` and the method harder to predict. The value can be a nested path (`"profile.displayName"`); indices, keys and child paths are appended to it.
- **The display name** comes from `WithName`, then `[Display(Name)]` on the selected member, then the last segment of the path (`"Account.Contact[0].Email"` → `Email`), then the member name. `[Display]` wins over the path because it's explicit text for people; the path is for machines.
- `PropertyName` and the localization keys stay member-based (`Email.Value`, `SignUp_Email_Value_NotEmpty_Error`), because they identify the C# member for localization resources.
- `Paths` lists the `WithPath` path.

### Base for the Blazor resolver

The planned `Iodine.Validation.Blazor` maps a path to a `FieldIdentifier` without reflection (DEFERRED). The constants are the generator's list of every path a validator can report and the member chain behind each one; the resolver will be generated from the same walk.

## Alternatives considered

- **Nested classes per object** (`Paths.Home.City`): reads well, but collides with constants for the object itself (`Paths.Home`), and a nested validator's paths would have to be copied in.
- **`nameof`-style helpers** taking a selector lambda: needs expression trees at run time or another generator pass for each call site.
- **Applying path naming to `WithPath`**: rejected above; a caller who wants the naming can leave `WithPath` out.
- **Static readonly strings** instead of `const`: constants can be used in `switch` cases and attribute arguments, and cost nothing.

## Consequences

- Every generated validator gains a nested `Paths` class; a user member named `Paths` on a validator would conflict.
- New public API: `IRuleBuilder<T, TProperty>.WithPath`.
- IODINE0044 also covers `WithPath`.
- Generating code with a member named after a C# keyword (`@class`) now escapes it in member accesses too.
