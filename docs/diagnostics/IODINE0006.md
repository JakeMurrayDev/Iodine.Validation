# IODINE0006: Validator has more than one Rules method

Severity: Error

## Cause

A validator declares more than one valid `Rules` method (for example, in two parts of a partial class). Only the first is read.

## Example

```csharp
public sealed partial class OrderValidator : Validator<Order>
{
    static void Rules(RuleSet<Order> r) { }
}

public sealed partial class OrderValidator
{
    static void Rules(RuleSet<Order> r) { }   // IODINE0006
}
```

## How to fix

Keep a single `Rules` method; move the other rules into it, or into a separate validator that you `Include`.
