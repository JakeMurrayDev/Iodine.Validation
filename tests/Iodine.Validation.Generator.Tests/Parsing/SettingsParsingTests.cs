using System.Text.Json;
using CsCheck;

namespace Iodine.Validation.Generator.Tests.Parsing;

public class SettingsParsingTests
{
    private const string Model = """
        public sealed record Address(string PostalCode);

        public sealed record Customer(
            string FirstName,
            [property: System.Text.Json.Serialization.JsonPropertyName("e_mail")] string EmailAddress,
            Address HomeAddress);

        """;

    private const string Rules = """
        {
            static void Rules(RuleSet<Customer> r)
            {
                r.RuleFor(x => x.FirstName).NotEmpty();
                r.RuleFor(x => x.EmailAddress).NotEmpty();
                r.RuleFor(x => x.HomeAddress.PostalCode).NotEmpty();
            }
        }
        """;

    [Theory]
    [InlineData("", "FirstName", "EmailAddress", "HomeAddress.PostalCode")]
    [InlineData("PathNaming = PathNaming.CamelCase", "firstName", "emailAddress", "homeAddress.postalCode")]
    [InlineData("PathNaming = PathNaming.Json", "firstName", "e_mail", "homeAddress.postalCode")]
    [InlineData("PathNaming = PathNaming.Json, JsonNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower", "first_name", "e_mail", "home_address.postal_code")]
    [InlineData("PathNaming = PathNaming.Json, JsonNamingPolicy = JsonKnownNamingPolicy.KebabCaseUpper", "FIRST-NAME", "e_mail", "HOME-ADDRESS.POSTAL-CODE")]
    [InlineData("PathNaming = PathNaming.Json, JsonContext = typeof(SnakeUpperContext)", "FIRST_NAME", "e_mail", "HOME_ADDRESS.POSTAL_CODE")]
    [InlineData("PathNaming = PathNaming.Json, JsonContext = typeof(WebContext)", "firstName", "e_mail", "homeAddress.postalCode")]
    [InlineData("PathNaming = PathNaming.Json, JsonContext = typeof(PlainContext)", "FirstName", "e_mail", "HomeAddress.PostalCode")]
    public void Paths_follow_the_validator_naming(string arguments, string first, string email, string postalCode)
    {
        ParserHarness.Result result = Run("", "[Validator(" + arguments + ")]");

        Assert.Equal([first, email, postalCode], result.Nodes.Select(n => n.Chain!.Path));
        Assert.Equal(["FirstName", "EmailAddress", "HomeAddress.PostalCode"], result.Nodes.Select(n => n.Chain!.Rules.AsImmutableArray()[0].Descriptor!.PropertyName));
    }

    [Fact]
    public void Assembly_defaults_apply_unless_the_validator_sets_a_property()
    {
        const string Defaults = "[assembly: ValidatorDefaults(PathNaming = PathNaming.Json, JsonNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower)]";

        Assert.Equal("first_name", Run(Defaults, "[Validator]").Chain().Path);
        Assert.Equal("firstName", Run(Defaults, "[Validator(PathNaming = PathNaming.CamelCase)]").Chain().Path);
        Assert.Equal("FIRST-NAME", Run(Defaults, "[Validator(JsonNamingPolicy = JsonKnownNamingPolicy.KebabCaseUpper)]").Chain().Path);
    }

    [Fact]
    public void Validator_attribute_sets_execution_options()
    {
        ParserHarness.Result result = Run("", "[Validator(StopOnFirstFailure = true, Lifetime = ValidatorLifetime.Scoped)]");

        ValidatorModel model = result.Model;
        Assert.True(model.StopOnFirstFailure);
        Assert.Equal(LifetimeKind.Scoped, model.Lifetime);
        Assert.True(model.HasInstance);
        Assert.False(model.IsGeneric);
        Assert.True(model.ModelIsReferenceType);
        Assert.Equal("global::Sample.Customer", model.ModelType);
        Assert.Equal("global::Sample.CustomerValidator", model.FullyQualifiedName);
    }

    [Fact]
    public void Shape_flags_reflect_the_declaration()
    {
        ParserHarness.Result result = ParserHarness.Run("""
            using Iodine.Validation;

            namespace Sample;

            public readonly record struct Point(int X);

            public static partial class Outer<TOuter>
            {
                [Validator]
                internal sealed partial class PointValidator(string name) : Validator<Point>
                {
                    static void Rules(RuleSet<Point> r) { }

                    public string Name => name;
                }
            }
            """);

        ValidatorModel model = result.Model;
        Assert.True(model.IsGeneric);
        Assert.False(model.HasInstance);
        Assert.False(model.ModelIsReferenceType);
        Assert.Equal("global::Sample.Outer<TOuter>.PointValidator", model.FullyQualifiedName);
    }

    [Fact]
    public void Usings_of_the_Rules_file_are_copied_fully_qualified()
    {
        ParserHarness.Result result = ParserHarness.Run("""
            using System.Text;
            using static System.Math;
            using Builder = System.Text.StringBuilder;
            using Iodine.Validation;
            using System.Text;

            namespace Sample
            {
                using System.Linq;

                public sealed record Item(int Size);

                [Validator]
                public sealed partial class ItemValidator : Validator<Item>
                {
                    static void Rules(RuleSet<Item> r) { r.RuleFor(x => x.Size).Must(s => Abs(s) < 10 && new[] { s }.Any()); }
                }
            }
            """);

        result.AssertNoDiagnostics();
        Assert.Equal(
            [
                "using global::System.Text;",
                "using static global::System.Math;",
                "using Builder = global::System.Text.StringBuilder;",
                "using global::Iodine.Validation;",
                "using global::System.Linq;",
            ],
            result.Model.Usings.AsImmutableArray());
    }

    [Theory]
    [InlineData("")]
    [InlineData("A")]
    [InlineData("URLValue")]
    [InlineData("IOStream")]
    [InlineData("XMLHttpRequest")]
    [InlineData("ABC")]
    [InlineData("Name2Value")]
    [InlineData("already_snake")]
    [InlineData("With Space")]
    [InlineData("ÄpfelÜber")]
    public void Naming_policies_match_System_Text_Json(string name) => AssertMatchesSystemTextJson(name);

    [Fact]
    public void Naming_policies_match_System_Text_Json_for_any_identifier()
    {
        Gen.String[Gen.OneOf(Gen.Char['A', 'Z'], Gen.Char['a', 'z'], Gen.Char['0', '9'], Gen.Const('_'), Gen.Const(' '))]
            .Sample(AssertMatchesSystemTextJson);
    }

    private static void AssertMatchesSystemTextJson(string name)
    {
        Assert.Equal(JsonNamingPolicy.CamelCase.ConvertName(name), NamingPolicy.Apply(NamingPolicyKind.CamelCase, name));
        Assert.Equal(JsonNamingPolicy.SnakeCaseLower.ConvertName(name), NamingPolicy.Apply(NamingPolicyKind.SnakeCaseLower, name));
        Assert.Equal(JsonNamingPolicy.SnakeCaseUpper.ConvertName(name), NamingPolicy.Apply(NamingPolicyKind.SnakeCaseUpper, name));
        Assert.Equal(JsonNamingPolicy.KebabCaseLower.ConvertName(name), NamingPolicy.Apply(NamingPolicyKind.KebabCaseLower, name));
        Assert.Equal(JsonNamingPolicy.KebabCaseUpper.ConvertName(name), NamingPolicy.Apply(NamingPolicyKind.KebabCaseUpper, name));
        Assert.Equal(name, NamingPolicy.Apply(NamingPolicyKind.None, name));
    }

    private static ParserHarness.Result Run(string assemblyAttributes, string validatorAttribute) =>
        ParserHarness.Run(
            "using System.Text.Json;\nusing System.Text.Json.Serialization;\nusing Iodine.Validation;\nusing TestRules;\n\n"
            + assemblyAttributes
            + "\n\nnamespace Sample;\n\n"
            + Model
            + """
                [JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseUpper)]
                public sealed class SnakeUpperContext { }

                [JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
                public sealed class WebContext { }

                public sealed class PlainContext { }

                """
            + validatorAttribute
            + "\npublic sealed partial class CustomerValidator : Validator<Customer>\n"
            + Rules);
}
