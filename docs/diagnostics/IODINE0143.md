# IODINE0143: No DataAnnotations to lower

Severity: Warning

## Cause

`r.IncludeDataAnnotations()` is called, but no public property of the validated type, its base types or its positional record parameters has a DataAnnotations validation attribute. The call has no effect. Non-validating attributes such as `[Display]` and `[DataType]` don't count.

## Example

```csharp
public sealed record Tag(string Name);

[Validator]
public sealed partial class TagValidator : Validator<Tag>
{
    static void Rules(RuleSet<Tag> r) => r.IncludeDataAnnotations(); // IODINE0143
}
```

## How to fix

Remove the call, or annotate the members you meant to validate:

```csharp
public sealed record Tag([Required, MaxLength(20)] string Name);
```
