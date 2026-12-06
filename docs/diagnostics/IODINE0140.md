# IODINE0140: Validation attribute isn't lowered

Severity: Warning

## Cause

`r.IncludeDataAnnotations()` found a `ValidationAttribute` that it doesn't lower to a rule: a custom subclass of `ValidationAttribute` (including subclasses of the built-in attributes), a built-in attribute outside the supported set (such as `[CreditCard]`, `[FileExtensions]` or `[CustomValidation]`), or any validation attribute applied to the type itself. Running these would need attribute instances, reflection and a `ValidationContext` at runtime, so they aren't checked (ADR 0013, ADR 0029). The diagnostic is reported on the `IncludeDataAnnotations()` call and names the attribute and the member.

## Example

```csharp
public sealed class EvenAttribute : ValidationAttribute
{
    public override bool IsValid(object? value) => value is int i && i % 2 == 0;
}

public sealed class Ticket
{
    [Even] public int Seat { get; init; }
}

[Validator]
public sealed partial class TicketValidator : Validator<Ticket>
{
    static void Rules(RuleSet<Ticket> r) => r.IncludeDataAnnotations(); // IODINE0140
}
```

## How to fix

Express the check as a rule. Keep the attribute if other frameworks still read it:

```csharp
static void Rules(RuleSet<Ticket> r)
{
    r.IncludeDataAnnotations();
    r.RuleFor(x => x.Seat).Must(static seat => seat % 2 == 0).WithCode("Even");
}
```

For a check you reuse, write a `[Rule]` method (ADR 0017).
