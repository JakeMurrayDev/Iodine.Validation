using System.Collections.Immutable;

namespace Iodine.Validation.Generator.Tests.Parsing;

public class ChainParsingTests
{
    [Fact]
    public void Bound_rules_resolve_to_rule_methods_with_descriptors()
    {
        ParserHarness.Result result = ParserHarness.Run("""
            using Iodine.Validation;
            using TestRules;

            namespace Sample;

            public sealed record CreateUser(string Email, string Name);

            [Validator]
            public sealed partial class CreateUserValidator : Validator<CreateUser>
            {
                static void Rules(RuleSet<CreateUser> r)
                {
                    r.RuleFor(x => x.Email).Present().MaxChars(100).WithMessage("Too long.");
                }
            }
            """);

        result.AssertNoDiagnostics();
        ChainModel chain = result.Chain();
        chain.ValueExpression.Should().Be("__instance.Email");
        chain.ValueType.Should().Be("string");
        chain.Path.Should().Be("Email");
        chain.NullGuards.AsImmutableArray().Should().BeEmpty();
        chain.StopOnFailure.Should().BeTrue();
        chain.IncludeValue.Should().BeFalse();
        chain.Condition.Should().BeNull();

        RuleCallModel notEmpty = result.Rule(rule: 0);
        notEmpty.Kind.Should().Be(RuleCallKind.Check);
        notEmpty.FailureCondition.Should().Be("!global::TestRules.Checks.Present(__value)");
        notEmpty.Descriptor.Should().Be(new DescriptorModel(
                "Present",
                "Email",
                "Email",
                "{DisplayName} must not be empty.",
                SeverityKind.Error,
                new(["CreateUser_Email_Present_Error", "CreateUser_Present_Error", "Present_Error"]),
                default,
                null));

        RuleCallModel maximumLength = result.Rule(rule: 1);
        maximumLength.FailureCondition.Should().Be("!global::TestRules.Checks.MaxChars(__value, 100)");
        maximumLength.Descriptor!.Code.Should().Be("MaxLen");
        maximumLength.Descriptor.Template.Should().Be("Too long.");
        maximumLength.Descriptor.Args.AsImmutableArray().Should().Equal(new RuleArgModel("MaxLength", "100"));
        result.Model.Usings.AsImmutableArray().Should().Equal("using global::Iodine.Validation;", "using global::TestRules;");
    }

    [Fact]
    public void Same_compilation_rules_and_everything_after_them_resolve_by_name()
    {
        ParserHarness.Result result = ParserHarness.Run("""
            using Iodine.Validation;
            using TestRules;

            namespace Sample;

            public static class SkuRules
            {
                [Rule(Code = "Sku", Message = "{DisplayName} must be a valid SKU.")]
                public static bool IsSku(string? value) => value is { Length: 8 };
            }

            public sealed record Line(string Sku);

            [Validator]
            public sealed partial class LineValidator : Validator<Line>
            {
                static void Rules(RuleSet<Line> r)
                {
                    r.RuleFor(x => x.Sku).IsSku().WithSeverity(Severity.Warning).Present().WithCode("Required").Must(v => v!.Length > 1);
                }
            }
            """);

        result.AssertNoDiagnostics();
        ImmutableArray<RuleCallModel> rules = result.Chain().Rules.AsImmutableArray();
        rules.Length.Should().Be(3);
        rules[0].FailureCondition.Should().Be("!global::Sample.SkuRules.IsSku(__value)");
        rules[0].Descriptor!.Code.Should().Be("Sku");
        rules[0].Descriptor!.Severity.Should().Be(SeverityKind.Warning);
        rules[1].FailureCondition.Should().Be("!global::TestRules.Checks.Present(__value)");
        rules[1].Descriptor!.Code.Should().Be("Required");
        rules[2].FailureCondition.Should().Be("!(__value!.Length > 1)");
        rules[2].Descriptor!.Code.Should().Be("Must");
        rules[2].Descriptor!.Template.Should().Be("{DisplayName} is invalid.");
    }
}
