# Conditions and execution

Conditions decide whether rules run, cross-property rules compare members of the same object, and cascade settings decide when validation stops.

## `When` and `Unless` on a chain

Put `When` or `Unless` at the start of a chain, before its rules. The condition applies to the whole chain:

```csharp
r.RuleFor(x => x.VatNumber).When(x => x.IsCompany).NotEmpty().Matches(VatPattern());
r.RuleFor(x => x.Email).Unless(x => x.IsGuest).NotEmpty().EmailAddress();
```

A condition after a rule is a compile error ([IODINE0043](/diagnostics/IODINE0043)), so the code always reads in the order it runs:

```csharp
r.RuleFor(x => x.VatNumber).NotEmpty().When(x => x.IsCompany);   // IODINE0043
```

The condition takes the instance. It can be a lambda, which is inlined, or a method group, which becomes a direct call:

```csharp
r.RuleFor(x => x.VatNumber).When(IsCompany).NotEmpty();

private static bool IsCompany(Customer customer) => customer.Kind == CustomerKind.Company;
```

Each condition is evaluated once, as a plain `if`.

## `When` and `Unless` blocks

To guard several chains, pass a block:

```csharp
r.When(x => x.IsCompany, company =>
{
    company.RuleFor(x => x.CompanyName).NotEmpty();
    company.RuleFor(x => x.VatNumber).NotEmpty();
});

r.Unless(x => x.IsGuest, member => member.RuleFor(x => x.Email).NotEmpty());
```

Inside a block, call rules on the block's parameter. Blocks can nest; nested blocks become nested `if` statements.

There is no `RequiredIf` rule. Write `When(...).NotEmpty()` instead.

## Cross-property rules

Comparison rules accept a selector for another member of the same object:

```csharp
r.RuleFor(x => x.End).GreaterThan(x => x.Start);
r.RuleFor(x => x.ConfirmPassword).Equal(x => x.Password);
r.RuleFor(x => x.Quantity).InclusiveBetween(x => x.MinQuantity, x => x.MaxQuantity);
```

The other value is read directly. If its selector passes through a `null`, the chain is skipped.

For anything a comparison can't express, use `Must` with two parameters, or an object-level rule:

```csharp
r.RuleFor(x => x.Discount).Must((order, discount) => discount <= order.Total);
r.Must(x => x.Lines.Count < 100).WithMessage("Too many lines.");
```

## Within a chain: stop at the first failure

A chain stops at its first failed rule. For a `null` name, this reports `NotNull` and nothing else:

```csharp
r.RuleFor(x => x.Name).NotNull().MinimumLength(3);
```

To check every rule in a chain, start it with `Cascade(Cascade.Continue)`:

```csharp
r.RuleFor(x => x.Password).Cascade(Cascade.Continue).MinimumLength(12).Matches(HasDigit()).Matches(HasSymbol());
```

Only errors stop a chain. A rule with `Severity.Warning` or `Severity.Info` that fails lets the chain continue.

## Across chains: continue

Every chain runs, so a result lists every invalid property. To stop after the first chain that produces an error, set `StopOnFirstFailure`:

```csharp
[Validator(StopOnFirstFailure = true)]
public sealed partial class LoginValidator : Validator<Login> { ... }
```

## Object-level rules are skipped on invalid properties

An object-level `r.Must(...)` runs only when no property rule produced an error. This stops a check like `x.Start < x.End` from running on data that already failed simpler checks. To run it regardless, add `EvenIfPropertiesInvalid()`:

```csharp
r.Must(x => x.Start < x.End).WithMessage("Start must precede end.").EvenIfPropertiesInvalid();
```

## `Validate` versus `IsValid`

The two entry points have different jobs:

- `Validate` collects every issue, of every severity, and returns a `ValidationResult`.
- `IsValid` returns `false` at the first error. It builds no paths, formats nothing, and doesn't evaluate warning or info rules.

Use `IsValid` for yes-or-no checks on hot paths, such as filtering a stream of messages.

## Modes are compile-time

Cascade, stop-on-first-failure and object-level skipping are resolved when the code is generated. Each combination produces its own straight-line code; there are no runtime flags on the hot path. There is no runtime options parameter to override them per call.

## Related decision records

- [0008: Execution modes and cascade](/adr/0008-execution-modes-and-cascade)
- [0010: Conditions and cross-property rules](/adr/0010-conditions-and-cross-property-rules)
