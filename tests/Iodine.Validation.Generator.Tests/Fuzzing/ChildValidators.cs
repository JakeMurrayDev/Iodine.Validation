namespace Iodine.Validation.Generator.Tests.Fuzzing;

internal static class ChildValidators
{
    public static readonly ValidatorSpec Inner = new(
        "FuzzInnerValidator",
        "FuzzInner",
        StopOnFirstFailure: false,
        CamelCase: false,
        IncludeValues: false,
        [
            Chain(
                Members.Own<FuzzInner>("Code", ValueKind.String, static i => i.Code),
                Error(RuleCatalog.Rule("NotEmpty()", "NotEmpty", static (_, v) => PresenceRules.NotEmpty((string?)v))),
                Error(RuleCatalog.Rule("MaximumLength(3)", "MaximumLength", static (_, v) => StringRules.MaximumLength((string?)v, 3)))),
            Chain(
                Members.Own<FuzzInner>("Level", ValueKind.Int, static i => i.Level),
                new ChainRule(RuleCatalog.Rule("GreaterThanOrEqual(0)", "GreaterThanOrEqual", static (_, v) => ComparisonRules.GreaterThanOrEqual((int)v!, 0)), Severity.Warning, null, null)),
            new ObjectNode(new Predicate("x => x.Level != 100", static o => ((FuzzInner)o).Level != 100), Severity.Error, "Hundred", null, null, EvenIfPropertiesInvalid: false),
            new SetNode(
                "Extra",
                [
                    Chain(
                        Members.Own<FuzzInner>("Level", ValueKind.Int, static i => i.Level),
                        new ChainRule(RuleCatalog.Rule("LessThan(50)", "LessThan", static (_, v) => ComparisonRules.LessThan((int)v!, 50)), Severity.Error, "InnerLevel", null)),
                ]),
        ]);

    public static readonly ValidatorSpec Item = new(
        "FuzzItemValidator",
        "FuzzItem",
        StopOnFirstFailure: false,
        CamelCase: true,
        IncludeValues: false,
        [
            Chain(
                Members.Own<FuzzItem>("Name", ValueKind.String, static i => i.Name),
                Error(RuleCatalog.Rule("NotNull()", "NotNull", static (_, v) => PresenceRules.NotNull((string?)v))),
                Error(RuleCatalog.Rule("MinimumLength(2)", "MinimumLength", static (_, v) => StringRules.MinimumLength((string?)v, 2)))),
            Chain(
                Members.Own<FuzzItem>("Quantity", ValueKind.Int, static i => i.Quantity),
                new ChainRule(RuleCatalog.Rule("GreaterThan(0)", "GreaterThan", static (_, v) => ComparisonRules.GreaterThan((int)v!, 0)), Severity.Info, null, null),
                Error(RuleCatalog.Rule("LessThan(10)", "LessThan", static (_, v) => ComparisonRules.LessThan((int)v!, 10)))),
            new ObjectNode(new Predicate("x => x.Quantity != 7", static o => ((FuzzItem)o).Quantity != 7), Severity.Error, "Seven", null, null, EvenIfPropertiesInvalid: true),
        ]);

    public static readonly ValidatorSpec Base = new(
        "FuzzBaseValidator",
        "FuzzModel",
        StopOnFirstFailure: false,
        CamelCase: false,
        IncludeValues: true,
        [
            Chain(
                Members.Name,
                new ChainRule(RuleCatalog.Rule("MaximumLength(5)", "MaximumLength", static (_, v) => StringRules.MaximumLength((string?)v, 5)), Severity.Error, "BaseName", null)),
            new SetNode(
                "Audit",
                [
                    Chain(
                        Members.Count,
                        new ChainRule(RuleCatalog.Rule("LessThan(10)", "LessThan", static (_, v) => ComparisonRules.LessThan((int)v!, 10)), Severity.Warning, "BaseCount", null)),
                ]),
            new ObjectNode(new Predicate("x => x.Count != 3", static o => ((FuzzModel)o).Count != 3), Severity.Error, "BaseThree", null, null, EvenIfPropertiesInvalid: false),
        ]);

    public static readonly ValidatorSpec[] All = [Inner, Item, Base];

    private static ChainRule Error(RuleCall call) => new(call, Severity.Error, null, null);

    private static ChainNode Chain(Member target, params ChainRule[] rules) =>
        new(target, ForEach: false, [], rules, Continue: false, IncludeValue: false, WithName: null);
}
