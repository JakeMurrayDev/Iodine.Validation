using Microsoft.CodeAnalysis;

namespace Iodine.Validation.Generator.Tests;

public class ValidatorGeneratorTests
{
    private const string Source = """
        using Iodine.Validation;

        namespace Sample;

        public sealed record CreateUser(string Email, int Age);

        [Validator]
        public sealed partial class CreateUserValidator : Validator<CreateUser>
        {
            static void Rules(RuleSet<CreateUser> r) { }
        }
        """;

    [Fact]
    public void Emits_partial_for_validator()
    {
        GeneratorDriver driver = GeneratorDriverHelper.CreateDriver()
            .RunGenerators(GeneratorDriverHelper.Compile(Source), TestContext.Current.CancellationToken);

        Snapshot.Match(driver);
    }

    [Fact]
    public void Pipeline_is_cached_across_unrelated_edits()
    {
        var compilation = GeneratorDriverHelper.Compile(Source);
        GeneratorDriver driver = GeneratorDriverHelper.CreateDriver().RunGenerators(compilation, TestContext.Current.CancellationToken);

        var edited = compilation.AddSyntaxTrees(
            GeneratorDriverHelper.Parse("namespace Other; public class Unrelated { }", TestContext.Current.CancellationToken));
        driver = driver.RunGenerators(edited, TestContext.Current.CancellationToken);

        GeneratorRunResult result = driver.GetRunResult().Results.Single();
        var outputs = result.TrackedSteps[TrackingNames.Validators]
            .SelectMany(step => step.Outputs)
            .Select(o => o.Reason);

        // Cached = not recomputed; Unchanged = recomputed but equal. Either way nothing is re-emitted.
        Assert.All(outputs, reason => Assert.Contains(reason, new[] { IncrementalStepRunReason.Cached, IncrementalStepRunReason.Unchanged }));
    }
}
