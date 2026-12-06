namespace Iodine.Validation.Generator.Tests.Fuzzing;

public class FuzzFindingsTests
{
    [Fact]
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
}
