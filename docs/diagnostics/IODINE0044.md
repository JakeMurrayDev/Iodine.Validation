# IODINE0044: Modifier argument must be a constant

Severity: Error

## Cause

The argument of `WithMessage`, `WithCode`, `WithSeverity`, `WithName`, `WithPath` or `Cascade` isn't a constant. These values are baked into the generated rule descriptor (ADR 0007) or, for `WithPath`, into the reported path and the generated `Paths` class (ADR 0039). The modifier is ignored.

## Example

```csharp
r.RuleFor(x => x.Sku).NotEmpty().WithMessage(Messages.SkuRequired);   // IODINE0044 when SkuRequired is static readonly
r.RuleFor(x => x.Email.Value).NotEmpty().WithPath(FieldNames.Email);  // IODINE0044 when FieldNames.Email isn't const
```

## How to fix

Use a literal or a `const`: `public const string SkuRequired = "...";`. For localized messages, use the descriptor's localization keys instead.
