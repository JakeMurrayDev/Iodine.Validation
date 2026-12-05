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
                    r.RuleFor(x => x.Email).NotEmpty().MaximumLength(100).WithMessage("Too long.");
                }
            }
            """);

        result.AssertNoDiagnostics();
        ChainModel chain = result.Chain();
        Assert.Equal("__instance.Email", chain.ValueExpression);
        Assert.Equal("string", chain.ValueType);
        Assert.Equal("Email", chain.Path);
        Assert.Empty(chain.NullGuards.AsImmutableArray());
        Assert.True(chain.StopOnFailure);
        Assert.False(chain.IncludeValue);
        Assert.Null(chain.Condition);

        RuleCallModel notEmpty = result.Rule(rule: 0);
        Assert.Equal(RuleCallKind.Check, notEmpty.Kind);
        Assert.Equal("!global::TestRules.Checks.NotEmpty(__value)", notEmpty.FailureCondition);
        Assert.Equal(
            new DescriptorModel(
                "NotEmpty",
                "Email",
                "Email",
                "{DisplayName} must not be empty.",
                SeverityKind.Error,
                new(["CreateUser_Email_NotEmpty_Error", "CreateUser_NotEmpty_Error", "NotEmpty_Error"]),
                default,
                null),
            notEmpty.Descriptor);

        RuleCallModel maximumLength = result.Rule(rule: 1);
        Assert.Equal("!global::TestRules.Checks.MaximumLength(__value, 100)", maximumLength.FailureCondition);
        Assert.Equal("MaxLen", maximumLength.Descriptor!.Code);
        Assert.Equal("Too long.", maximumLength.Descriptor.Template);
        Assert.Equal([new RuleArgModel("MaxLength", "100")], maximumLength.Descriptor.Args.AsImmutableArray());
        Assert.Equal(["using global::Iodine.Validation;", "using global::TestRules;"], result.Model.Usings.AsImmutableArray());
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
                    r.RuleFor(x => x.Sku).IsSku().WithSeverity(Severity.Warning).NotEmpty().WithCode("Required").Must(v => v!.Length > 1);
                }
            }
            """);

        result.AssertNoDiagnostics();
        ImmutableArray<RuleCallModel> rules = result.Chain().Rules.AsImmutableArray();
        Assert.Equal(3, rules.Length);
        Assert.Equal("!global::Sample.SkuRules.IsSku(__value)", rules[0].FailureCondition);
        Assert.Equal("Sku", rules[0].Descriptor!.Code);
        Assert.Equal(SeverityKind.Warning, rules[0].Descriptor!.Severity);
        Assert.Equal("!global::TestRules.Checks.NotEmpty(__value)", rules[1].FailureCondition);
        Assert.Equal("Required", rules[1].Descriptor!.Code);
        Assert.Equal("!(__value!.Length > 1)", rules[2].FailureCondition);
        Assert.Equal("Must", rules[2].Descriptor!.Code);
        Assert.Equal("{DisplayName} is invalid.", rules[2].Descriptor!.Template);
    }
}
