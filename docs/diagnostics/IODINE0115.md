# IODINE0115: EvenIfInvalid on a chain without async rules

## Trigger

`EvenIfInvalid` is used on a chain that has no async rules of its own. It only lets the chain's own async rules run on input that already has errors; synchronous rules always run, and child validators decide for their own rules. This is a warning.

## Example

```csharp
r.RuleFor(x => x.Name).NotEmpty().EvenIfInvalid(); // IODINE0115
```

## Fix

Remove `EvenIfInvalid`, or move it to the chain whose async rule should always run:

```csharp
r.RuleFor(x => x.Vat).VatIsValid().EvenIfInvalid();
```
