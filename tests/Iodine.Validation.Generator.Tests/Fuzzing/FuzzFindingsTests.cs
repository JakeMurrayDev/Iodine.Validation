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

    [Theory]
    [InlineData(1, 0)]
    [InlineData(2, 1)]
    [InlineData(3, 1)]
    public void Case_switch_in_a_parallel_async_chain_inside_a_rule_set_runs_for_that_set(int sets, int expectedErrors)
    {
        using GeneratedValidator validator = GeneratedValidator.Load("""
            using Iodine.Validation;
            using Iodine.Validation.Generator.Tests.Fuzzing;

            namespace FuzzOut;

            [Validator(AsyncExecution = AsyncExecution.Parallel)]
            public sealed partial class SlotValidator : Validator<FuzzModel>
            {
                static void Rules(RuleSet<FuzzModel> r)
                {
                    r.RuleSet(Sets.Extra, b =>
                    {
                        b.RuleFor(x => x.Slot)
                            .Case<int>(c => c.Must(x => x > 6))
                            .Case<FuzzItem>(_ => { })
                            .Case<FuzzInner>(_ => { })
                            .MustAsync((v, ct) => AsyncChecks.Check(v, 1, true, ct)).WithSeverity(Severity.Warning);
                    });
                }
            }

            public static class Probe
            {
                public static ValidationResult Validate(FuzzModel value, int sets) => SlotValidator.Instance.ValidateAsync(value, (SlotValidator.Sets)sets).AsTask().GetAwaiter().GetResult();

                public static bool IsValid(FuzzModel value) => SlotValidator.Instance.IsValidAsync(value).AsTask().GetAwaiter().GetResult();
            }
            """);

        ValidationResult result = validator.Validate(Model() with { Slot = new FuzzSlot(6) }, sets);

        result.Errors.ToArray().Count(static e => e.Severity == Severity.Error).Should().Be(expectedErrors);
    }

    [Fact]
    public void Case_switch_with_an_async_rule_validates_through_an_async_case_method()
    {
        using GeneratedValidator validator = GeneratedValidator.Load("""
            using Iodine.Validation;
            using Iodine.Validation.Generator.Tests.Fuzzing;

            namespace FuzzOut;

            [Validator]
            public sealed partial class PetValidator : Validator<FuzzModel>
            {
                static void Rules(RuleSet<FuzzModel> r)
                {
                    r.RuleFor(x => x.Pet)
                        .Case<FuzzDog>(c => c.RuleFor(x => x.Name).MustAsync((v, ct) => AsyncChecks.Check(v, 0, true, ct)).WithCode("Remote"));
                }
            }

            public static class Probe
            {
                public static ValidationResult Validate(FuzzModel value, int sets) => PetValidator.Instance.ValidateAsync(value, (PetValidator.Sets)sets).AsTask().GetAwaiter().GetResult();

                public static bool IsValid(FuzzModel value) => PetValidator.Instance.IsValidAsync(value).AsTask().GetAwaiter().GetResult();
            }
            """);

        ValidationResult failing = validator.Validate(Model() with { Pet = new FuzzDog("Rex", 1) }, 1);
        ValidationResult passing = validator.Validate(Model() with { Pet = new FuzzDog("Bo", 1) }, 1);

        failing.Errors.ToArray().Select(static e => e.Path).Should().Equal("Pet.Name");
        passing.IsValid.Should().BeTrue();
    }

    private static FuzzModel Model() => new(
        "a", null, 0, 0, null, 0m, 0m, default, default, default, null, [], [], null, null, null, [], [], default);
}
