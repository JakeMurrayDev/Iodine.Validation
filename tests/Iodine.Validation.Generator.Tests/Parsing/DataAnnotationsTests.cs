using Microsoft.CodeAnalysis;

namespace Iodine.Validation.Generator.Tests.Parsing;

public class DataAnnotationsTests
{
    private const string Prelude = """
        using System;
        using System.Collections.Generic;
        using System.ComponentModel;
        using System.ComponentModel.DataAnnotations;
        using Iodine.Validation;

        namespace Sample;

        public enum Plan { Free, Pro }

        """;

    private const string SignUp = """
        public sealed class SignUp
        {
            [Required, StringLength(50, MinimumLength = 2), Display(Name = "Full name")]
            public string Name { get; init; } = "";

            [Required(AllowEmptyStrings = true), EmailAddress]
            public string Email { get; init; } = "";

            [Compare(nameof(Email), ErrorMessage = "{0} must match {1}.")]
            public string ConfirmEmail { get; init; } = "";

            [Range(18, 120)]
            public int Age { get; init; }

            [Range(0.01, double.MaxValue)]
            public decimal Deposit { get; init; }

            [Range(typeof(DateOnly), "2000-01-01", "2099-12-31")]
            public DateOnly? Start { get; init; }

            [Range(0, 10, MinimumIsExclusive = true)]
            public double Score { get; init; }

            [MinLength(1), MaxLength(5)]
            public List<string> Tags { get; init; } = [];

            [Length(2, 3)]
            public string[] Codes { get; init; } = [];

            [RegularExpression("[A-Z]{3}", ErrorMessageResourceName = "CodeFormat")]
            public string? Currency { get; init; }

            [Url, DisplayName("Web site")]
            public string? Site { get; init; }

            [Phone]
            public string? Mobile { get; init; }

            [Base64String]
            public string? Avatar { get; init; }

            [AllowedValues("red", "green")]
            public string? Colour { get; init; }

            [DeniedValues(0, 13)]
            public int Slot { get; init; }

            [EnumDataType(typeof(Plan))]
            public Plan Plan { get; init; }

            [Required]
            public int? Referrer { get; init; }

            [Required]
            public int Count { get; init; }

            [MaxLength]
            public string? Notes { get; init; }

            public string? Unannotated { get; init; }
        }

        """;

    [Fact]
    public void Lowered_validator_matches_snapshot()
    {
        GeneratorDriver driver = GeneratorDriverHelper.CreateDriver().RunGenerators(
            GeneratorDriverHelper.Compile(Prelude + SignUp + Validator("SignUp", "r.IncludeDataAnnotations(); r.RuleFor(x => x.Name).NotEqual(\"admin\");")),
            TestContext.Current.CancellationToken);

        Snapshot.Match(driver);
    }

    [Fact]
    public void Each_annotated_member_becomes_one_chain_in_declaration_order_with_required_first()
    {
        ParserHarness.Result result = Run(SignUp + Validator("SignUp", "r.IncludeDataAnnotations();"));

        result.AssertNoDiagnostics();
        result.Nodes.Select(n => n.Chain!.Path).Should().Equal(
            "Name", "Email", "ConfirmEmail", "Age", "Deposit", "Start", "Score", "Tags", "Codes", "Currency", "Site", "Mobile", "Avatar", "Colour", "Slot", "Plan", "Referrer");
        Codes(result, 0).Should().Equal("NotEmpty", "Length");
        Codes(result, 1).Should().Equal("NotNull", "EmailAddress");
        Codes(result, 6).Should().Equal("GreaterThan", "LessThanOrEqual");
        Codes(result, 7).Should().Equal("MinCount", "MaxCount");
        Codes(result, 8).Should().Equal("Count");
        Codes(result, 15).Should().Equal("IsInEnum");
        result.Nodes.Should().OnlyContain(n => n.Chain!.StopOnFailure && n.Chain.NullGuards.Length == 0);
    }

    [Fact]
    public void Display_attributes_and_error_messages_shape_the_descriptor()
    {
        ParserHarness.Result result = Run(SignUp + Validator("SignUp", "r.IncludeDataAnnotations();"));

        DescriptorModel name = result.Rule(0, 1).Descriptor!;
        name.DisplayName.Should().Be("Full name");
        name.Template.Should().Be("{DisplayName} must be between {Min} and {Max} characters.");
        name.Args.AsImmutableArray().Select(a => a.Name + "=" + a.ValueExpression).Should().Equal("Min=2", "Max=50");

        DescriptorModel compare = result.Rule(2, 0).Descriptor!;
        compare.Template.Should().Be("{DisplayName} must match Email.");
        compare.ComparisonName.Should().Be("Email");
        result.Rule(2, 0).FailureCondition.Should().Be("!global::Iodine.Validation.ComparisonRules.Equal(__value, __instance.Email)");

        DescriptorModel currency = result.Rule(9, 0).Descriptor!;
        currency.LocalizationKeys.AsImmutableArray().Should().Equal("CodeFormat", "SignUp_Currency_Matches_Error", "SignUp_Matches_Error", "Matches_Error");
        result.Rule(9, 0).FailureCondition.Should().StartWith("__value is { Length: > 0 } && !global::Iodine.Validation.StringRules.Matches(__value, __arg");

        result.Rule(10, 0).Descriptor!.DisplayName.Should().Be("Web site");
    }

    [Fact]
    public void Numbered_placeholders_map_to_rule_arguments()
    {
        ParserHarness.Result result = Run("""
            public sealed class Box
            {
                [StringLength(10, MinimumLength = 2, ErrorMessage = "{0}: {2} to {1:N0}, {{literal}}")]
                public string? Label { get; init; }

                [Range(1, 5, ErrorMessage = "{0} in [{1}, {2}]")]
                public int Size { get; init; }

                [Range(1, 5, MaximumIsExclusive = true, ErrorMessage = "{0} in [{1}, {2})")]
                public int Depth { get; init; }

                [MaxLength(3, ErrorMessage = "{0} max {1}")]
                public List<int>? Items { get; init; }
            }

            """ + Validator("Box", "r.IncludeDataAnnotations();"));

        result.AssertNoDiagnostics();
        result.Rule(0, 0).Descriptor!.Template.Should().Be("{DisplayName}: {Min} to {Max}, {literal}");
        result.Rule(1, 0).Descriptor!.Template.Should().Be("{DisplayName} in [{From}, {To}]");
        result.Rule(2, 0).Descriptor!.Template.Should().Be("{DisplayName} in [1, 5)");
        result.Rule(2, 1).Descriptor!.Template.Should().Be("{DisplayName} in [1, 5)");
        result.Rule(3, 0).Descriptor!.Template.Should().Be("{DisplayName} max {Max}");
    }

    [Fact]
    public void Range_bounds_are_converted_to_the_member_type()
    {
        ParserHarness.Result result = Run("""
            public sealed class Prices
            {
                [Range(1, 100)] public decimal Price { get; init; }
                [Range(0.5, 2.5)] public float Ratio { get; init; }
                [Range(1.0, double.MaxValue)] public long Units { get; init; }
                [Range(typeof(decimal), "0.01", "9.99")] public decimal? Fee { get; init; }
                [Range(typeof(TimeSpan), "00:01:00", "01:00:00")] public TimeSpan Wait { get; init; }
            }

            """ + Validator("Prices", "r.IncludeDataAnnotations();"));

        result.AssertNoDiagnostics();
        result.Rule(0, 0).FailureCondition.Should().Be("!global::Iodine.Validation.ComparisonRules.InclusiveBetween(__value, 1M, 100M)");
        result.Rule(1, 0).FailureCondition.Should().Be("!global::Iodine.Validation.ComparisonRules.InclusiveBetween(__value, 0.5F, 2.5F)");
        result.Rule(2, 0).FailureCondition.Should().Be("!global::Iodine.Validation.ComparisonRules.InclusiveBetween(__value, 1L, 9223372036854775807L)");
        result.Rule(3, 0).FailureCondition.Should().Be("!global::Iodine.Validation.ComparisonRules.InclusiveBetween(__value, 0.01M, 9.99M)");
        result.Rule(4, 0).FailureCondition.Should().Contain("InclusiveBetween(__value, __arg");
        result.Model.StaticArgs.AsImmutableArray().Select(a => a.Initializer).Should().Contain(
            "global::System.TimeSpan.Parse(\"00:01:00\", global::System.Globalization.CultureInfo.InvariantCulture)");
    }

    [Fact]
    public void Positional_record_parameters_and_inherited_members_are_read()
    {
        ParserHarness.Result result = Run("""
            public abstract class Entity
            {
                [Required] public virtual string? Id { get; init; }
            }

            public sealed class Customer : Entity
            {
                [MaxLength(5)] public override string? Id { get; init; }
            }

            public sealed record Person([Required, Display(Name = "Given name")] string? First, [property: MinLength(2)] string Last);

            """ + Validator("Customer", "r.IncludeDataAnnotations();") + Validator("Person", "r.IncludeDataAnnotations();", "PersonValidator"));

        result.AssertNoDiagnostics();
        ParserHarness.Result customer = result with { Models = [result.Validator("CustomerValidator")] };
        customer.Nodes.Should().ContainSingle();
        Codes(customer, 0).Should().Equal("NotEmpty", "MaximumLength");

        result.Nodes.Select(n => n.Chain!.Path).Should().Equal("First", "Last");
        result.Rule(0, 0).Descriptor!.DisplayName.Should().Be("Given name");
    }

    [Fact]
    public void Lowered_rules_respect_their_position_and_enclosing_blocks()
    {
        ParserHarness.Result result = Run("""
            public sealed class Note { [Required] public string? Text { get; init; } }

            """ + Validator("Note", "r.RuleFor(x => x.Text).MaximumLength(9); r.When(x => x.Text != null, w => w.IncludeDataAnnotations());"));

        result.AssertNoDiagnostics();
        result.Nodes.Should().HaveCount(2);
        result.Nodes[1].Kind.Should().Be(RuleNodeKind.Condition);
        result.Nodes[1].Children.AsImmutableArray().Should().ContainSingle().Which.Chain!.Rules.AsImmutableArray()[0].Descriptor!.Code.Should().Be("NotEmpty");
    }

    [Fact]
    public void IODINE0140_custom_and_unsupported_validation_attributes_are_reported()
    {
        ParserHarness.Result result = Run("""
            public sealed class EvenAttribute : ValidationAttribute
            {
                public override bool IsValid(object? value) => value is int i && i % 2 == 0;
            }

            [Even]
            public sealed class Card
            {
                [Even] public int Number { get; init; }
                [FileExtensions(Extensions = "png"), DataType(DataType.ImageUrl)] public string? Logo { get; init; }
            }

            """ + Validator("Card", "r.IncludeDataAnnotations();"));

        result.WithId("IODINE0140").Select(d => d.GetMessage()).Should().BeEquivalentTo(
            "Validation attribute 'Even' on 'Sample.Card' isn't lowered to a rule and won't be checked; express it with Must(...)",
            "Validation attribute 'Even' on 'Card.Number' isn't lowered to a rule and won't be checked; express it with Must(...)",
            "Validation attribute 'FileExtensions' on 'Card.Logo' isn't lowered to a rule and won't be checked; express it with Must(...)");
        result.WithId("IODINE0140").Should().OnlyContain(d => result.Located(d) == "r.IncludeDataAnnotations()" && d.Severity == DiagnosticSeverity.Warning);
        result.Nodes.Should().BeEmpty();
    }

    [Fact]
    public void IODINE0141_IValidatableObject_is_reported()
    {
        ParserHarness.Result result = Run("""
            public sealed class Period : IValidatableObject
            {
                [Required] public string? Name { get; init; }
                public IEnumerable<ValidationResult> Validate(ValidationContext context) => [];
            }

            """ + Validator("Period", "r.IncludeDataAnnotations();"));

        result.AssertSingle("IODINE0141", "r.IncludeDataAnnotations()").GetMessage().Should().Contain("'Sample.Period' implements IValidatableObject");
        result.Nodes.Should().ContainSingle();
    }

    [Fact]
    public void IODINE0142_attributes_that_do_not_fit_the_member_are_reported()
    {
        ParserHarness.Result result = Run("""
            public sealed class Odd
            {
                [StringLength(5)] public int A { get; init; }
                [MinLength(1)] public int B { get; init; }
                [EmailAddress] public int C { get; init; }
                [Range(1.5, 3)] public int D { get; init; }
                [Range(typeof(int), "1", "9")] public long E { get; init; }
                [Range(typeof(Uri), "a", "b")] public Uri? F { get; init; }
                [Range(typeof(int), "one", "9")] public int G { get; init; }
                [RegularExpression("(")] public string? H { get; init; }
                [AllowedValues(1, "two")] public int I { get; init; }
                [DeniedValues(null)] public string? J { get; init; }
                [Compare("Missing")] public string? K { get; init; }
                [Compare(nameof(A))] public string? L { get; init; }
                [EnumDataType(typeof(Plan))] public int M { get; init; }
                [Length(1, 2)] public int N { get; init; }
            }

            """ + Validator("Odd", "r.IncludeDataAnnotations();"));

        result.WithId("IODINE0142").Should().HaveCount(14);
        result.WithId("IODINE0142").Select(d => d.GetMessage()).Should().Contain(
            "'[StringLength]' on 'Odd.A' can't be lowered and won't be checked: it applies only to strings",
            "'[Range]' on 'Odd.D' can't be lowered and won't be checked: the bounds can't be represented as 'int' without changing their value",
            "'[Range]' on 'Odd.E' can't be lowered and won't be checked: the operand type 'int' isn't the member's type",
            "'[AllowedValues]' on 'Odd.I' can't be lowered and won't be checked: the value \"two\" isn't a 'int'",
            "'[DeniedValues]' on 'Odd.J' can't be lowered and won't be checked: null can't be denied because a null value always passes; add [Required]",
            "'[Compare]' on 'Odd.L' can't be lowered and won't be checked: 'A' has a different type");
        result.WithId("IODINE0142").Single(d => d.GetMessage().Contains("Odd.H", StringComparison.Ordinal)).GetMessage().Should().Contain("the pattern is invalid");
        result.Nodes.Should().BeEmpty();
    }

    [Fact]
    public void IODINE0143_a_type_without_annotations_is_reported()
    {
        ParserHarness.Result result = Run("""
            public sealed class Plain { [Display(Name = "X")] public string? Name { get; init; } }

            """ + Validator("Plain", "r.IncludeDataAnnotations();"));

        result.AssertSingle("IODINE0143", "r.IncludeDataAnnotations()").GetMessage().Should().Contain("'Sample.Plain'");
    }

    [Fact]
    public void IODINE0144_unknown_numbered_placeholders_are_reported_and_kept()
    {
        ParserHarness.Result result = Run("""
            public sealed class Tag { [Required(ErrorMessage = "{0} needs {3}")] public string? Name { get; init; } }

            """ + Validator("Tag", "r.IncludeDataAnnotations();"));

        result.AssertSingle("IODINE0144", "r.IncludeDataAnnotations()").GetMessage().Should().Contain("'{3}'");
        result.Rule().Descriptor!.Template.Should().Be("{DisplayName} needs {3}");
    }

    private static IEnumerable<string> Codes(ParserHarness.Result result, int chain) =>
        result.Chain(chain).Rules.AsImmutableArray().Select(r => r.Descriptor!.Code);

    private static string Validator(string model, string rules, string? name = null) =>
        "[Validator] public sealed partial class " + (name ?? model + "Validator") + " : Validator<" + model + "> { static void Rules(RuleSet<" + model + "> r) { " + rules + " } }\n";

    private static ParserHarness.Result Run(string declarations) => ParserHarness.Run(Prelude + declarations);
}
