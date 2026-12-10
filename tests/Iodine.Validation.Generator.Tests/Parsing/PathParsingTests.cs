namespace Iodine.Validation.Generator.Tests.Parsing;

public class PathParsingTests
{
    private const string Prelude = """
        using System.ComponentModel.DataAnnotations;
        using Iodine.Validation;
        using TestRules;

        namespace Sample;

        public sealed record Signal(string Value);

        public sealed record Line(string Sku);

        public sealed record SignUp(Signal Email, Signal Nick, [property: Display(Name = "Your handle")] Signal Handle, string FirstName, Line[] Lines);

        """;

    [Fact]
    public void WithPath_replaces_the_path_and_names_the_constant()
    {
        ParserHarness.Result result = RunRules("r.RuleFor(x => x.Email.Value).Present().WithPath(\"Email\");");

        result.AssertNoDiagnostics();
        result.Chain().Path.Should().Be("Email");
        result.Chain().PathName.Should().Be("Email");
        result.Rule().Descriptor!.DisplayName.Should().Be("Email");
        result.Rule().Descriptor!.PropertyName.Should().Be("Email.Value");
    }

    [Fact]
    public void Without_WithPath_the_constant_is_named_after_the_members()
    {
        ParserHarness.Result result = RunRules("r.RuleFor(x => x.Email.Value).Present();");

        result.Chain().Path.Should().Be("Email.Value");
        result.Chain().PathName.Should().Be("Email_Value");
        result.Rule().Descriptor!.DisplayName.Should().Be("Value");
    }

    [Fact]
    public void WithPath_takes_the_display_name_from_its_last_segment()
    {
        ParserHarness.Result result = RunRules("r.RuleFor(x => x.Email.Value).Present().WithPath(\"Account.Contact[0].Email\");");

        result.Chain().Path.Should().Be("Account.Contact[0].Email");
        result.Chain().PathName.Should().Be("Account_Contact_0_Email");
        result.Rule().Descriptor!.DisplayName.Should().Be("Email");
    }

    [Fact]
    public void WithName_and_Display_win_over_the_path()
    {
        ParserHarness.Result named = RunRules("r.RuleFor(x => x.Nick.Value).Present().WithPath(\"Nick\").WithName(\"Nickname\");");
        ParserHarness.Result displayed = RunRules("r.RuleFor(x => x.Handle).NotNull().WithPath(\"UserHandle\");");

        named.Rule().Descriptor!.DisplayName.Should().Be("Nickname");
        displayed.Rule().Descriptor!.DisplayName.Should().Be("Your handle");
        displayed.Chain().Path.Should().Be("UserHandle");
    }

    [Fact]
    public void WithPath_applies_to_every_rule_of_the_chain_wherever_it_appears()
    {
        ParserHarness.Result result = RunRules("r.RuleFor(x => x.Email.Value).WithPath(\"Email\").Present().MaxChars(5);");

        result.AssertNoDiagnostics();
        result.Chain().Path.Should().Be("Email");
        result.Rule(rule: 0).Descriptor!.DisplayName.Should().Be("Email");
        result.Rule(rule: 1).Descriptor!.DisplayName.Should().Be("Email");
    }

    [Fact]
    public void WithPath_is_used_verbatim_whatever_the_path_naming()
    {
        ParserHarness.Result result = ParserHarness.Run(Prelude + """
            [Validator(PathNaming = PathNaming.CamelCase)]
            public sealed partial class SignUpValidator : Validator<SignUp>
            {
                static void Rules(RuleSet<SignUp> r)
                {
                    r.RuleFor(x => x.FirstName).Present();
                    r.RuleFor(x => x.Email.Value).Present().WithPath("Email");
                }
            }
            """);

        result.AssertNoDiagnostics();
        result.Chain(0).Path.Should().Be("firstName");
        result.Chain(0).PathName.Should().Be("FirstName");
        result.Chain(1).Path.Should().Be("Email");
    }

    [Fact]
    public void WithPath_on_a_collection_names_the_elements()
    {
        ParserHarness.Result result = RunRules("r.RuleForEach(x => x.Lines).NotNull().WithPath(\"Items\");");

        result.AssertNoDiagnostics();
        result.Chain().IsForEach.Should().BeTrue();
        result.Chain().Path.Should().Be("Items");
        result.Chain().PathName.Should().Be("Items");
    }

    [Theory]
    [InlineData("Email", "Email")]
    [InlineData("email", "Email")]
    [InlineData("contact.email", "Contact_Email")]
    [InlineData("lines[0].sku", "Lines_0_Sku")]
    [InlineData("first_name", "First_name")]
    [InlineData("e-mail", "E_Mail")]
    [InlineData("2fa", "_2fa")]
    [InlineData("[0]", "_0")]
    [InlineData("tags[\"a b\"]", "Tags_A_B")]
    [InlineData("", "")]
    [InlineData("...", "")]
    public void Path_names_are_identifiers(string path, string name)
    {
        PathNames.FromPath(path).Should().Be(name);
    }

    [Theory]
    [InlineData("Email", "Email")]
    [InlineData("Contact.Email", "Email")]
    [InlineData("Lines[0].Sku", "Sku")]
    [InlineData("Tags[0]", "Tags")]
    [InlineData("Grid[0][1]", "Grid")]
    [InlineData("Contact.", null)]
    [InlineData("", null)]
    [InlineData("[0]", null)]
    public void The_last_segment_names_the_value(string path, string? segment)
    {
        PathNames.LastSegment(path).Should().Be(segment);
    }

    private static ParserHarness.Result RunRules(string rules) =>
        ParserHarness.Run(Prelude + "[Validator] public sealed partial class SignUpValidator : Validator<SignUp> { static void Rules(RuleSet<SignUp> r) { " + rules + " } }");
}
