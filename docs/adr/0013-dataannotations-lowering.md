# 0013. Opt-in DataAnnotations lowering

- Status: Accepted
- Date: 2026-12-05

## Decision

`r.IncludeDataAnnotations()` makes the generator read `System.ComponentModel.DataAnnotations` attributes on `T`'s members **at compile time** and lower them to the equivalent inline rules (the `[OptionsValidator]` technique):

| Attribute | Lowered to |
|---|---|
| `[Required]` | `NotNull` / `NotEmpty` (honouring `AllowEmptyStrings`) |
| `[Range]` | `InclusiveBetween` (honouring exclusive flags) |
| `[StringLength]`, `[MinLength]`, `[MaxLength]`, `[Length]` | length rules |
| `[EmailAddress]`, `[Url]`, `[Phone]`, `[Base64String]` | matching built-ins |
| `[RegularExpression]` | regex rule (pattern emitted via `[GeneratedRegex]`) |
| `[AllowedValues]`, `[DeniedValues]` | `In` / `NotIn` |

- `[Display(Name=...)]` ⇒ `DisplayName`; `ErrorMessage =` ⇒ message template.
- No attribute instantiation, no reflection at runtime.
- **Custom `ValidationAttribute` subclasses and `IValidatableObject` are not bridged**; an analyzer warning names them and suggests a `Must(...)`.
- Opt-in per validator.

## Alternatives considered

- Ignore DataAnnotations — loses an easy migration path.
- Lowering plus a runtime bridge for custom attributes — reintroduces `ValidationContext` allocations and reflection-driven behaviour.
