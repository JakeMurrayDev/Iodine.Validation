# IODINE0007: Validated type has public setters

Severity: Info

## Cause

The validated type has a public, non-`init` setter (or a public mutable field). `Validated<T>` proves a value passed validation, but a mutable value can change afterwards, so the proof is only as strong as the type's immutability (ADR 0015).

## Example

```csharp
public sealed class Draft { public string Title { get; set; } = ""; }

[Validator]
public sealed partial class DraftValidator : Validator<Draft>   // IODINE0007
{
    static void Rules(RuleSet<Draft> r) => r.RuleFor(x => x.Title).NotEmpty();
}
```

## How to fix

Prefer immutable models (`init` accessors or positional records). If the type must be mutable, this message is informational and can be left as is.
