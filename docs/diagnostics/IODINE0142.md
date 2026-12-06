# IODINE0142: Validation attribute can't be lowered

Severity: Warning

## Cause

`r.IncludeDataAnnotations()` supports the attribute, but not on this member or with these arguments, so the attribute isn't checked. The message gives the reason, for example:

- a string attribute (`[StringLength]`, `[EmailAddress]`, `[RegularExpression]`, ...) on a member that isn't a `string`;
- `[MinLength]`, `[MaxLength]` or `[Length]` on a member that is neither a string nor a collection;
- `[Range]` bounds that can't be represented in the member's type without changing their value (`[Range(1.5, 3)]` on an `int`), an operand type that isn't the member's type, or a type the generator can't parse bounds for;
- an invalid `[RegularExpression]` pattern;
- `[AllowedValues]`/`[DeniedValues]` values of another type than the member, or `[DeniedValues(null)]`;
- `[Compare]` naming a missing member or one of a different type;
- `[EnumDataType]` naming another type than the member's enumeration.

## Example

```csharp
public sealed class Seat
{
    [Range(1.5, 3)] public int Row { get; init; }
}

[Validator]
public sealed partial class SeatValidator : Validator<Seat>
{
    static void Rules(RuleSet<Seat> r) => r.IncludeDataAnnotations(); // IODINE0142
}
```

## How to fix

Correct the attribute so it fits the member, for example `[Range(2, 3)]`, or remove it and write the rule explicitly:

```csharp
r.RuleFor(x => x.Row).InclusiveBetween(2, 3);
```
