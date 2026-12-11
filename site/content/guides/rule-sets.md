# Rule sets and cases

Rule sets group rules you want to run only sometimes, and cases apply different rules to each case of a union or each subtype of a class hierarchy.

## Declaring rule sets

Wrap rules in `r.RuleSet(Sets.Name, ...)`. The generator collects the names you use and emits a `[Flags]` enumeration called `Sets` on the validator:

```csharp
[Validator]
public sealed partial class CustomerValidator : Validator<Customer>
{
    static void Rules(RuleSet<Customer> r)
    {
        r.RuleFor(x => x.Name).NotEmpty();

        r.RuleSet(Sets.Create, create => create.RuleFor(x => x.Id).Empty());
        r.RuleSet(Sets.Update, update => update.RuleFor(x => x.Id).NotEmpty());
    }
}

// generated
[Flags]
public enum Sets { Default = 1, Create = 2, Update = 4 }
```

`Sets.Create` compiles because the enumeration is generated from the names you use. Code that runs a set refers to `CustomerValidator.Sets.Update`, so a misspelled set name is a compile error, not a set that silently never runs.

Rules outside any `RuleSet` block belong to `Default`. Each block takes exactly one set ([IODINE0050](/diagnostics/IODINE0050)); write two blocks to put rules in two sets.

## Running rule sets

`Validate` takes the sets to run. The default is `Sets.Default`:

```csharp
// Default rules only: Name
CustomerValidator.Instance.Validate(customer);

// Only the Update rules: Id
CustomerValidator.Instance.Validate(customer, CustomerValidator.Sets.Update);

// Both
CustomerValidator.Instance.Validate(customer, CustomerValidator.Sets.Default | CustomerValidator.Sets.Update);
```

Async validators take the sets the same way: `ValidateAsync(customer, CustomerValidator.Sets.Update, cancellationToken)`.

`IsValid` and `TryValidate` run the `Default` set.

Each block is emitted as a bit test, `if ((sets & Sets.Update) != 0)`. Running several sets costs nothing extra on valid input.

## Rule sets in nested validators

Sets pass to child and included validators **by name**. If `OrderValidator.Sets.Bulk` is requested and the child `OrderLineValidator` also declares a `Bulk` set, the child runs its `Bulk` rules. A child without a set of that name runs its `Default` rules.

```csharp
[Validator]
public sealed partial class OrderLineValidator : Validator<OrderLine>
{
    static void Rules(RuleSet<OrderLine> r)
    {
        r.RuleFor(x => x.Quantity).GreaterThan(0);
        r.RuleSet(Sets.Bulk, bulk => bulk.RuleFor(x => x.Quantity).GreaterThanOrEqual(100));
    }
}
```

## Cases for unions

On .NET 11, C# unions let a value be one of several case types. `Case<T>` applies rules to one case:

```csharp
public sealed record Card(string Number, int Cvv);
public readonly record struct BankTransfer(string Iban);
public readonly record struct Cash(decimal Amount);

public union Payment(Card, BankTransfer, Cash);

[Validator]
public sealed partial class PaymentValidator : Validator<Payment>
{
    static void Rules(RuleSet<Payment> r)
    {
        r.Case<Card>(card => card.Include<CardValidator>());
        r.Case<BankTransfer>(transfer => transfer.RuleFor(t => t.Iban).NotEmpty().Length(15, 34));
        r.Case<Cash>(_ => { });
    }
}
```

A case block is a rule set of the case type, so everything you can write at the top of `Rules` works inside it: `RuleFor`, `RuleForEach`, `Must`, `When`, `Include` and nested `Case`. Apply a validator for the case with `Include`.

The generator checks the cases:

- A union case without a `Case` block is a warning ([IODINE0124](/diagnostics/IODINE0124)). Acknowledge cases with no rules with `Case<Cash>(_ => { })`.
- A type that isn't a case of the union is an error ([IODINE0120](/diagnostics/IODINE0120)).
- Duplicate and unreachable cases are errors ([IODINE0122](/diagnostics/IODINE0122), [IODINE0123](/diagnostics/IODINE0123)).
- The `Case` calls of one switch must be written together ([IODINE0125](/diagnostics/IODINE0125)).

A union that declares `TryGetValue(out T)` members is matched without boxing. Others are matched with `Value is T`.

## Cases for class hierarchies

`Case<T>` also works on a base class or interface, using a type test:

```csharp
[Validator]
public sealed partial class AnimalValidator : Validator<Animal>
{
    static void Rules(RuleSet<Animal> r)
    {
        r.RuleFor(x => x.Name).NotEmpty();
        r.Case<Puppy>(puppy => puppy.RuleFor(x => x.AgeInWeeks).LessThan(52));
        r.Case<Dog>(dog => dog.RuleFor(x => x.Barks).LessThan(10));
        r.Case<Cat>(cat => cat.RuleFor(x => x.Lives).InclusiveBetween(1, 9));
    }
}
```

Cases are tested in order and at most one runs, so put more specific types first: `Puppy` before `Dog` if `Puppy` derives from `Dog`. The case type must derive from or implement the value's type ([IODINE0121](/diagnostics/IODINE0121)). Exhaustiveness isn't checked for hierarchies.

## Cases on a member

`Case` also works at the end of a chain, for a member whose type is a union or a base type:

```csharp
r.RuleFor(x => x.Pet)
    .NotNull()
    .Case<Dog>(dog => dog.RuleFor(x => x.Barks).LessThan(10))
    .Case<Cat>(cat => cat.RuleFor(x => x.Lives).InclusiveBetween(1, 9));

r.RuleForEach(x => x.Pets).Case<Dog>(dog => dog.RuleFor(x => x.Name).NotEmpty());
```

Cases add no path segment: an error on a dog's `Barks` is at `Pet.Barks`. A `null` value, or a union with no value, matches no case.

A case on a chain belongs to the chain's rule set, so it can't contain `RuleSet` blocks ([IODINE0126](/diagnostics/IODINE0126)). A top-level `r.Case` can.

## Protobuf `oneof`

For a protobuf `oneof`, or any enumeration that says which member is set, use `OneOf`. See [Protobuf](/guides/protobuf).

## Related decision records

- [0011: Include and typed rule sets](/adr/0011-include-and-typed-rule-sets)
- [0014: Case for unions and hierarchies](/adr/0014-case-for-unions-and-hierarchies)
- [0028: Case blocks are rule sets](/adr/0028-case-blocks-are-rule-sets)
