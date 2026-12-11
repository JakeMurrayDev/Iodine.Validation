# Protobuf

When your project references `Google.Protobuf`, the generator recognizes protoc-generated messages and validates them with protobuf-aware code: index loops, field presence, `oneof` cases and proto field names.

## No extra package

Protobuf support is part of the generator. There is no protobuf package to add, and the core library doesn't depend on `Google.Protobuf`. Messages are recognized by shape: a class that implements `IMessage<T>`, whose fields have matching `{Name}FieldNumber` constants.

For gRPC status details and a server interceptor, add [`Iodine.Validation.Grpc`](/guides/grpc).

## A validator for a message

Consider an `Order` message with a string `order_id`, an `optional string customer_note`, `repeated OrderLine lines`, `map<string, string> labels`, and a `oneof payment` with a `Card card` or a `string voucher_code`. Validators look like any other:

```csharp
[Validator(PathNaming = PathNaming.Proto)]
public sealed partial class OrderLineValidator : Validator<OrderLine>
{
    static void Rules(RuleSet<OrderLine> r)
    {
        r.RuleFor(x => x.Sku).NotEmpty();
        r.RuleFor(x => x.Quantity).GreaterThan(0);
    }
}

[Validator(PathNaming = PathNaming.Proto)]
public sealed partial class OrderValidator : Validator<Order>
{
    static void Rules(RuleSet<Order> r)
    {
        r.RuleFor(x => x.OrderId).NotEmpty();
        r.RuleFor(x => x.CustomerNote).NotNull();
        r.RuleForEach(x => x.Lines).SetValidator<OrderLineValidator>();
        r.RuleForEach(x => x.Labels).Must(l => l.Value.Length <= 10);
        r.OneOf(x => x.PaymentCase)
            .When(Order.PaymentOneofCase.Card, p => p.RuleFor(x => x.Card.CardNumber).Length(16, 16))
            .Otherwise(p => p.RuleFor(x => x.VoucherCode).NotEmpty());
    }
}
```

An invalid order reports paths such as `order_id`, `customer_note`, `lines[0].sku`, `labels["gift"]` and `card.card_number`.

## Repeated fields

`RuleForEach` over a `RepeatedField<T>` loops over `Count` and the indexer. Its enumerator would allocate; the index loop doesn't.

## Maps

`RuleForEach` over a `MapField<TKey, TValue>` validates each `KeyValuePair<TKey, TValue>`. To validate only the values, for example with a child validator, use `RuleForEachValue`:

```csharp
r.RuleForEachValue(x => x.Warehouses).SetValidator<WarehouseValidator>();
```

Entries are named by key: `labels["gift"]`, `warehouses[7]`.

A map is enumerated only when it isn't empty. **A non-empty `MapField` allocates one enumerator per validation**, because `MapField` has no allocation-free way to walk its entries. It is one of the [documented exceptions](/guides/performance#documented-exceptions) to zero allocation on valid input.

## Presence

On a field with presence, which has a `Has{Name}` property (proto3 `optional`, proto2 fields, and scalar members of a `oneof`), `NotNull()` checks `Has{Name}` and `Null()` checks `!Has{Name}`.

On a field that can never be null, such as a plain proto3 scalar, string, repeated or map field, `NotNull()` is a warning ([IODINE0162](/diagnostics/IODINE0162)). Use `NotEmpty()` to reject empty strings and lists.

Message fields and wrapper types (`StringValue`, `Int32Value`, ...) surface as nullable references or nullable values, so the ordinary null checks apply. `Timestamp` and `Duration` implement `IComparable<T>`, so the comparison rules work on them.

## `oneof` with `OneOf`

`r.OneOf(selector)` applies rules per case of an enumeration, such as a generated `*OneofCase`:

```csharp
r.RuleFor(x => x.PaymentCase).NotEqual(Order.PaymentOneofCase.None).WithMessage("Choose a payment method.");
r.OneOf(x => x.PaymentCase)
    .When(Order.PaymentOneofCase.Card, p => p.RuleFor(x => x.Card.CardNumber).CreditCard())
    .When(Order.PaymentOneofCase.VoucherCode, p => p.RuleFor(x => x.VoucherCode).Length(8, 8));
```

Only the block for the current case runs. A `oneof` with nothing set matches no `When`; the first line above makes it an error.

- Each `When` takes a constant case ([IODINE0163](/diagnostics/IODINE0163)) and a block of rules.
- `Otherwise` handles the remaining cases and must come last ([IODINE0164](/diagnostics/IODINE0164)).
- A case that is neither handled nor covered by `Otherwise` is a warning ([IODINE0160](/diagnostics/IODINE0160)). The `None` member of a protobuf `*OneofCase` is exempt.
- Handling a case twice is an error ([IODINE0161](/diagnostics/IODINE0161)).

`OneOf` works with any enumeration that says which member is set, not only protobuf. For C# unions and class hierarchies, use [`Case`](/guides/rule-sets).

## Proto path names

Two [path namings](/guides/paths) are made for protobuf:

| `PathNaming` | `AddressLine1` on `ShippingAddress` becomes |
|---|---|
| `Proto` | `shipping_address.address_line1` |
| `ProtoJson` | `shippingAddress.addressLine1`, or the field's `json_name` |

When the message's generated C# is in the same project, as with `Grpc.Tools`, the generator reads the embedded descriptor and uses the exact field names, including any explicit `json_name`. For messages from a referenced assembly, it derives the name from the C# name by reversing protoc's naming, and can't see an explicit `json_name`.

A `oneof` case property such as `PaymentCase` is named after the `oneof` (`payment`). Members of non-protobuf types fall back to the member name (`Proto`) or its camel case (`ProtoJson`).

## Not supported

Rules declared in `.proto` files, such as protovalidate's CEL expressions, are out of scope. Your C# `Rules` method is the single source of rules.

## Related decision records

- [0021: Protobuf support](/adr/0021-protobuf-support)
- [0030: Protobuf lowering details](/adr/0030-protobuf-lowering-details)
