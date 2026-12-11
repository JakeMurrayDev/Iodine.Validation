# Collections and nesting

Validators compose explicitly: you apply child validators with `SetValidator`, validate elements with `RuleForEach`, and reuse rules with `Include`, and the whole graph produces one result.

## Nested objects with `SetValidator`

```csharp
[Validator]
public sealed partial class AddressValidator : Validator<Address>
{
    static void Rules(RuleSet<Address> r)
    {
        r.RuleFor(x => x.City).NotEmpty().MaximumLength(50);
        r.RuleFor(x => x.PostCode).Matches(PostCode());
    }

    [GeneratedRegex("^[0-9]{5}$")]
    private static partial Regex PostCode();
}

[Validator]
public sealed partial class OrderValidator : Validator<Order>
{
    static void Rules(RuleSet<Order> r)
    {
        r.RuleFor(x => x.Shipping).NotNull().SetValidator<AddressValidator>();
    }
}
```

The child's errors are reported under the member's path: `Shipping.City`, `Shipping.PostCode`.

A `null` child is skipped by `SetValidator`. Put `NotNull()` before it to require the child. If `NotNull()` fails, the chain stops, so the child validator isn't run.

Composition is always explicit. A member is never validated just because a validator exists for its type.

## Collections with `RuleForEach`

`RuleForEach` applies a chain to each element:

```csharp
r.RuleForEach(x => x.Lines).SetValidator<OrderLineValidator>();
r.RuleForEach(x => x.Tags).NotEmpty().MaximumLength(30);
```

Element errors get an index: `Lines[2].Sku`, `Tags[0]`. Each element is checked on its own, so one bad element doesn't stop the others.

To check the collection itself, use a separate `RuleFor` chain:

```csharp
r.RuleFor(x => x.Lines).NotEmpty().MaxCount(50);
r.RuleForEach(x => x.Lines).SetValidator<OrderLineValidator>();
```

Arrays and `List<T>` are walked as spans. Other collections use their struct enumerator when they have one, and `foreach` otherwise. A `null` collection is skipped.

## Dictionaries with `RuleForEachValue`

`RuleForEachValue` validates each value of an `IReadOnlyDictionary<TKey, TValue>` and names the entry by its key:

```csharp
public sealed record Inventory(Dictionary<string, int> Stock, IReadOnlyDictionary<int, Address>? Warehouses);

[Validator]
public sealed partial class InventoryValidator : Validator<Inventory>
{
    static void Rules(RuleSet<Inventory> r)
    {
        r.RuleForEachValue(x => x.Stock).GreaterThanOrEqual(0);
        r.RuleForEachValue(x => x.Warehouses).SetValidator<AddressValidator>();
    }
}
```

Errors come back at `Stock["pears"]` and `Warehouses[7].City`: string keys are quoted, other keys are not. A valid dictionary allocates nothing.

## Reusing rules with `Include`

`Include` adds another validator's rules to this one. The other validator can be for the same type, or for a base class or interface of it:

```csharp
public interface IAuditable
{
    string CreatedBy { get; }
}

[Validator]
public sealed partial class AuditableValidator : Validator<IAuditable>
{
    static void Rules(RuleSet<IAuditable> r) => r.RuleFor(x => x.CreatedBy).NotEmpty();
}

[Validator]
public sealed partial class OrderValidator : Validator<Order>
{
    static void Rules(RuleSet<Order> r)
    {
        r.Include<AuditableValidator>();
        r.RuleFor(x => x.Customer).NotEmpty();
    }
}
```

Included rules report at the same paths as your own; they add no prefix. Include cycles are a compile error ([IODINE0063](/diagnostics/IODINE0063)). A type argument that isn't a validator is [IODINE0060](/diagnostics/IODINE0060), and one for an unrelated type is [IODINE0061](/diagnostics/IODINE0061).

## Validators with dependencies

A validator can take constructor parameters. It then has no static `Instance`, so a parent that uses it must receive it through its own constructor. The generator finds the parameter by type:

```csharp
[Validator]
public sealed partial class AddressValidator(IPostCodeDirectory directory) : Validator<Address> { ... }

[Validator]
public sealed partial class OrderValidator(AddressValidator addresses) : Validator<Order>
{
    static void Rules(RuleSet<Order> r) => r.RuleFor(x => x.Shipping).SetValidator<AddressValidator>();
}
```

If the parent has no such parameter, field or property, you get [IODINE0062](/diagnostics/IODINE0062) explaining what to add. Validators without dependencies are used through their `Instance` automatically. Resolve validators with dependencies from [dependency injection](/guides/dependency-injection).

## One collector, one result

Every validator in a graph writes into one shared error collector, passed by `ref`. There is one result per call, however deep the graph. Path prefixes are joined only when an error is added, so valid input allocates nothing, even with nested objects and collections.

Recursive types work: a validator can apply itself to a child of the same type. There is no built-in depth limit.

## Validators from other assemblies

`SetValidator` and `Include` accept validators from referenced assemblies. Each generated validator has a public `ValidateInto` method, hidden from IntelliSense, that composition uses. Composing across an assembly boundary still allocates nothing on success.

## Rule sets and async in nested validators

[Rule sets](/guides/rule-sets) pass to child and included validators by name. A child that has no set of that name runs its `Default` rules.

A validator that nests or includes an [async](/guides/async) validator becomes async itself.

## Related decision records

- [0006: Explicit composition, one shared collector](/adr/0006-explicit-composition-shared-collector)
- [0011: Include and typed rule sets](/adr/0011-include-and-typed-rule-sets)
- [0024: Composition across assemblies](/adr/0024-public-validate-into-and-cross-assembly-composition)
