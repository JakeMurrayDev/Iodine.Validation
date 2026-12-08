# 0034. CreditCard and IsEnumName rules

- Status: Accepted
- Date: 2026-12-08
- Amends: ADR 0017 (adds two rules to the catalog); ADR 0029 (`[CreditCard]` is now lowered)

## Context

The v1 catalog left out two rules that FluentValidation users expect: `CreditCard` and `IsEnumName`. Without them, `[CreditCard]` was reported by IODINE0140 and not checked, and validating enumeration names took a `Must` with a hand-written lookup.

## Decision

1. **`CreditCard`** is an ordinary `[Rule]` method on `StringRules`. It runs the same check as the DataAnnotations `CreditCardAttribute`: spaces and hyphens are ignored, any other non-ASCII-digit fails, and the digits must pass the Luhn checksum. A `null` string passes, and so does an empty string, as with the attribute. It allocates nothing.
2. **`[CreditCard]` lowers to `CreditCard`** under `IncludeDataAnnotations()`, on string members only, like `[Phone]`.
3. **`IsEnumName(typeof(TEnum))` and `IsEnumName(typeof(TEnum), caseSensitive)`** check that a string names a value of `TEnum`. The default comparison is case-sensitive. A `null` string passes. Numeric text, comma-separated flag combinations and names with surrounding white space fail. The check calls `Enum.TryParse<TEnum>` on a span, which is generic, AOT-safe and allocation-free.
4. **The enumeration is passed as `typeof(E)`**, as in FluentValidation: `.IsEnumName(typeof(Plan))`. The generator reads the type at compile time and calls the generic `EnumRules.IsEnumName<E>`, so generated validators don't box or reflect. Anything other than `typeof` an enumeration is IODINE0032; the case flag must be a constant (IODINE0031). Called directly, the `Type` overloads use `Enum.TryParse(Type, ...)`, which boxes.

## Alternatives considered

- **`.IsEnumName<Plan>()` through a C# extension block**: the compiler doesn't bind an explicit member type argument when the block's own type parameter has to be inferred from the receiver, and a classic extension method would need `.IsEnumName<Order, Plan>()`.
- **Lower `IsEnumName` to a `switch` over names at compile time**, like `IsInEnum`: faster for case-sensitive names, but it duplicates `Enum.TryParse` semantics for case-insensitive comparison. Measure first.
- **Reject empty strings in `CreditCard`**: it would no longer match the attribute, so lowering `[CreditCard]` would change behavior.

## Consequences

- New public API: `StringRules.CreditCard`, `StringRuleBuilderExtensions.CreditCard`, `EnumRules.IsEnumName` (`Type` and generic overloads), `EnumRuleBuilderExtensions.IsEnumName`.
- Diagnostic IODINE0032.
- IODINE0140 no longer reports `[CreditCard]`.
