namespace Iodine.Validation.Generator.Tests.Fuzzing;

public class FuzzFindingsTests
{
    private const string NestedConditionWarns =
        "Generator bug found by the differential fuzzer (KnownIssues.NullTestingConditionOnNestedChainWarns): "
        + "the chain condition is emitted after the null guard of a nested selector, so a condition that null-tests "
        + "the parent resets the flow state and the generated value read warns CS8602. Seed 7BWzImwb-Zi8 with the flag off. Remove Skip and the KnownIssues flag when fixed.";

    private const string FlagsIsInEnumDisagrees =
        "Disagreement found by the differential fuzzer (KnownIssues.FlagsIsInEnumDisagreesWithRuleMethod): "
        + "generated IsInEnum accepts combinations of [Flags] members, EnumRules.IsInEnum (Enum.IsDefined) rejects them. Seed 1uRBKij9TXi2 with the flag off. "
        + "Remove Skip and the KnownIssues flag once both agree.";

    [Fact(Skip = NestedConditionWarns)]
    public void Condition_that_null_tests_the_parent_of_a_nested_selector_compiles_without_warnings()
    {
        GeneratedValidator.CompileClean("""
            using Iodine.Validation;
            using Iodine.Validation.Generator.Tests.Fuzzing;

            namespace FuzzOut;

            [Validator]
            public sealed partial class InnerCodeValidator : Validator<FuzzModel>
            {
                static void Rules(RuleSet<FuzzModel> r)
                {
                    r.RuleFor(x => x.Inner!.Code).When(x => x.Inner == null || x.Inner.Level < 10).NotEmpty();
                }
            }
            """);
    }

    [Fact(Skip = FlagsIsInEnumDisagrees)]
    public void Generated_IsInEnum_agrees_with_the_rule_method_for_flag_combinations()
    {
        var model = new FuzzAccessModel(FuzzAccess.Read | FuzzAccess.Write);

        ValidationResult result = GeneratedValidator.ValidateOnce(
            """
            using Iodine.Validation;
            using Iodine.Validation.Generator.Tests.Fuzzing;

            namespace FuzzOut;

            [Validator]
            public sealed partial class AccessValidator : Validator<FuzzAccessModel>
            {
                static void Rules(RuleSet<FuzzAccessModel> r)
                {
                    r.RuleFor(x => x.Access).IsInEnum();
                }
            }
            """,
            "AccessValidator",
            model);

        Assert.Equal(EnumRules.IsInEnum(model.Access), result.IsValid);
    }
}
