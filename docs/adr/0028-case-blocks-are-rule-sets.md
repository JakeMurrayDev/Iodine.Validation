# 0028. Case blocks are rule sets of the case type

- Status: Accepted
- Date: 2026-12-06
- Supersedes: ADR 0014, as to the parameter of a `Case<T>` block and how a nested validator is applied in a case

## Context

ADR 0014 showed `.Case<Card>(c => c.SetValidator<CardValidator>())` next to `.Case<BankTransfer>(b => b.RuleFor(t => t.Iban).NotEmpty())`. One parameter type can't offer both: `SetValidator` is a rule-chain method and `RuleFor` is a rule-set method. The examples also left open how a case relates to rule sets, conditions and object-level rules.

## Decision

1. A case block is `Action<RuleSet<TCase>>`, on both `RuleSet<T>.Case<TCase>` and `IRuleBuilder<T, TProperty>.Case<TCase>`. Everything allowed at the top of `Rules` is allowed in a case: `RuleFor`, `RuleForEach`, `Must`, `When`/`Unless`, `Include` and nested `Case`. A validator for the case is applied with `c.Include<CardValidator>()`.
2. Consecutive `Case` calls form one switch, tested in order; at most one case runs. A switch's `Case` calls must be written together (IODINE0125).
3. Case types:
   - On a union (a type with `[Union]` or implementing `IUnion`), the case types are the parameter types of its public single-parameter constructors. Another type is an error (IODINE0120). A missing case is a warning (IODINE0124), acknowledged with `.Case<X>(_ => { })`.
   - On any other type, the case type must derive from or implement the value type (IODINE0121). Exhaustiveness isn't checked.
   - A duplicate case (IODINE0122) or a case after a case for one of its base types (IODINE0123) is an error.
4. Emission: each case body becomes a private method of the validator taking the case value by `in`, one for `Validate` and one for `IsValid`; empty bodies emit no method. Dispatch follows ADR 0014: `TryGetValue(out TCase)` when the union declares it, else `Value is TCase`, else `is TCase`. Paths are prefixed with the chain's path after the switch, so a case adds no segment, and nothing is allocated unless an issue is added.
5. A `null` value, and a union without a value, match no case.
6. A case of a rule chain belongs to the chain's rule set, so it can't contain `RuleSet` blocks (IODINE0126). A top-level `r.Case` can; its blocks are combined with the enclosing set as elsewhere.
7. A case body behaves like a nested validator for stopping and object-level rules: its object-level rules are skipped when its own property rules produced an error. A case that adds an Error stops the rest of its chain, like `SetValidator`.

## Alternatives considered

- **A case builder with both `SetValidator` and the rule-set methods** — a second surface for the same rules, and every rule-set feature would have to be added to it.
- **Inline case bodies into the caller** — `__instance` can't be rebound to the case value inside the caller, and generated locals would collide across cases.

## Consequences

- ADR 0014's `c => c.SetValidator<CardValidator>()` is written `c => c.Include<CardValidator>()`.
- Async case bodies (ADR 0018) get async twins of the case methods.
