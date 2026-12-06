# IODINE0141: IValidatableObject isn't called

Severity: Warning

## Cause

The validated type implements `System.ComponentModel.DataAnnotations.IValidatableObject`, and the validator calls `r.IncludeDataAnnotations()`. `IValidatableObject.Validate` takes a `ValidationContext` and returns an allocated sequence of `ValidationResult`s, so the generated validator doesn't call it (ADR 0013, ADR 0029).

## Example

```csharp
public sealed class Period : IValidatableObject
{
    [Required] public string? Name { get; init; }
    public DateOnly Start { get; init; }
    public DateOnly End { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (End < Start)
        {
            yield return new ValidationResult("End must not be before Start.");
        }
    }
}

[Validator]
public sealed partial class PeriodValidator : Validator<Period>
{
    static void Rules(RuleSet<Period> r) => r.IncludeDataAnnotations(); // IODINE0141
}
```

## How to fix

Move the checks of `Validate` into object-level or cross-property rules:

```csharp
static void Rules(RuleSet<Period> r)
{
    r.IncludeDataAnnotations();
    r.RuleFor(x => x.End).GreaterThanOrEqual(x => x.Start);
}
```
