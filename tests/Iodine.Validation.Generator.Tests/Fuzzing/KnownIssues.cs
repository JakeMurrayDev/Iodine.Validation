namespace Iodine.Validation.Generator.Tests.Fuzzing;

internal static class KnownIssues
{
    public static readonly bool NullTestingConditionOnNestedChainWarns = true;

    public static readonly bool FlagsIsInEnumDisagreesWithRuleMethod = true;

    public static bool Excludes(Member target, Condition condition) =>
        NullTestingConditionOnNestedChainWarns
        && target.Segments.Length > 1
        && condition.Predicate.Source.Contains("x.Inner", StringComparison.Ordinal);
}
