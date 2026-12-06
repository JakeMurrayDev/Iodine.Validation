# IODINE0123: Unreachable case

Severity: Error

## Cause

Cases are tested in order and at most one runs (ADR 0028). A case listed after a case for one of its base types never runs, because the earlier case already matches every value of the later type. The later block is dropped.

## Example

```csharp
r.Case<Dog>(d => d.RuleFor(x => x.Barks).LessThan(10));
r.Case<Puppy>(p => p.RuleFor(x => x.AgeInWeeks).LessThan(52));   // IODINE0123 when Puppy derives from Dog
```

## How to fix

List the more derived case first. If both blocks should run for a `Puppy`, put the shared rules in a validator and `Include` it in both cases.
