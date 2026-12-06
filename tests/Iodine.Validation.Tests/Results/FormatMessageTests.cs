using System.Globalization;

namespace Iodine.Validation.Tests.Results;

public class FormatMessageTests
{
    private static ValidationError Error(RuleDescriptor rule, object? attemptedValue = null) => new("Customer.Name", rule, attemptedValue);

    [Fact]
    public void Replaces_every_built_in_placeholder_and_named_arguments()
    {
        RuleDescriptor rule = TestRules.Create(
            "Between",
            template: "{DisplayName}|{PropertyName}|{PropertyValue}|{ComparisonName}|{Min}|{Max}",
            args: [new RuleArg("Min", 1), new RuleArg("Max", 10)],
            displayName: "Full name",
            propertyName: "Customer.Name",
            comparisonName: "Nickname");

        string message = Error(rule, "Bob").FormatMessage();

        message.Should().Be("Full name|Customer.Name|Bob|Nickname|1|10");
    }

    [Fact]
    public void Formats_arguments_with_the_invariant_culture_by_default()
    {
        RuleDescriptor rule = TestRules.Create("Max", template: "at most {Max} on {Day}", args: [new RuleArg("Max", 1234.5m), new RuleArg("Day", new DateOnly(2026, 12, 6))]);

        Error(rule).FormatMessage().Should().Be("at most 1234.5 on 12/06/2026");
    }

    [Fact]
    public void Formats_arguments_and_the_attempted_value_with_the_given_culture()
    {
        RuleDescriptor rule = TestRules.Create("Max", template: "{PropertyValue} > {Max}", args: [new RuleArg("Max", 1234.5)]);

        string message = Error(rule, 2000.25).FormatMessage(culture: new CultureInfo("de-DE"));

        message.Should().Be("2000,25 > 1234,5");
    }

    [Fact]
    public void Formats_values_that_do_not_fit_the_stack_buffer()
    {
        var value = new string('x', 100);
        RuleDescriptor rule = TestRules.Create("Long", template: "[{Value}] [{Big}]", args: [new RuleArg("Value", value), new RuleArg("Big", new LongFormattable())]);

        Error(rule).FormatMessage().Should().Be("[" + value + "] [" + LongFormattable.Text + "]");
    }

    [Fact]
    public void Formats_plain_objects_with_ToString_and_null_arguments_as_empty()
    {
        RuleDescriptor rule = TestRules.Create("X", template: "<{Plain}><{Missing}><{Flag}>", args: [new RuleArg("Plain", new Plain()), new RuleArg("Missing", null), new RuleArg("Flag", true)]);

        Error(rule).FormatMessage().Should().Be("<plain><><True>");
    }

    [Fact]
    public void Leaves_PropertyValue_verbatim_without_an_attempted_value()
    {
        RuleDescriptor rule = TestRules.Create("X", template: "got {PropertyValue}");

        Error(rule).FormatMessage().Should().Be("got {PropertyValue}");
    }

    [Fact]
    public void Leaves_ComparisonName_verbatim_without_a_comparison()
    {
        RuleDescriptor rule = TestRules.Create("X", template: "not {ComparisonName}");

        Error(rule).FormatMessage().Should().Be("not {ComparisonName}");
    }

    [Theory]
    [InlineData("no placeholders", "no placeholders")]
    [InlineData("{Unknown} stays", "{Unknown} stays")]
    [InlineData("{} stays", "{} stays")]
    [InlineData("unclosed {DisplayName", "unclosed {DisplayName")]
    [InlineData("{{DisplayName}}", "{Name}")]
    [InlineData("a } b {DisplayName}", "a } b Name")]
    [InlineData("{DisplayName}{DisplayName}", "NameName")]
    [InlineData("{displayname}", "{displayname}")]
    [InlineData("", "")]
    public void Handles_template_edge_cases(string template, string expected)
    {
        Error(TestRules.Create("X", template: template)).FormatMessage().Should().Be(expected);
    }

    [Fact]
    public void Returns_the_template_itself_when_it_has_no_placeholders()
    {
        RuleDescriptor rule = TestRules.Create("X", template: "Plain message.");

        Error(rule).FormatMessage().Should().BeSameAs(rule.DefaultTemplate);
    }

    [Fact]
    public void Uses_the_template_the_formatter_supplies()
    {
        RuleDescriptor rule = TestRules.Create("NotEmpty", keys: ["Customer_Name_NotEmpty_Error", "Customer_NotEmpty_Error", "NotEmpty_Error"]);
        var formatter = new DictionaryMessageFormatter(new Dictionary<string, string>
        {
            ["NotEmpty_Error"] = "generic {DisplayName}",
            ["Customer_NotEmpty_Error"] = "customer {DisplayName}",
        });

        Error(rule).FormatMessage(formatter).Should().Be("customer Name");
    }

    [Fact]
    public void Falls_back_to_the_default_template_when_the_formatter_has_none()
    {
        RuleDescriptor rule = TestRules.Create("NotEmpty", template: "default {DisplayName}");
        var formatter = new DictionaryMessageFormatter(new Dictionary<string, string> { ["Other_Error"] = "other" });

        Error(rule).FormatMessage(formatter).Should().Be("default Name");
    }

    [Fact]
    public void Dictionary_formatter_uses_LocalizationKey_when_there_are_no_keys()
    {
        RuleDescriptor rule = TestRules.Create("NotEmpty", keys: []);
        var formatter = new DictionaryMessageFormatter(new Dictionary<string, string> { ["NotEmpty_Error"] = "fallback" });

        rule.LocalizationKey.Should().Be("NotEmpty_Error");
        Error(rule).FormatMessage(formatter).Should().Be("fallback");
    }

    [Fact]
    public void Passes_the_resolved_culture_to_the_formatter()
    {
        var formatter = new CultureRecordingFormatter();
        ValidationError error = Error(TestRules.Create("X"));

        error.FormatMessage(formatter);
        formatter.Culture.Should().BeSameAs(CultureInfo.InvariantCulture);

        var french = new CultureInfo("fr-FR");
        error.FormatMessage(formatter, french);
        formatter.Culture.Should().BeSameAs(french);
    }

    [Fact]
    public void Default_error_has_no_message()
    {
        FluentActions.Invoking(() => default(ValidationError).FormatMessage()).Should().ThrowExactly<InvalidOperationException>();
    }

    private sealed class Plain
    {
        public override string ToString() => "plain";
    }

    private sealed class LongFormattable : ISpanFormattable
    {
        public static readonly string Text = new('y', 200);

        public string ToString(string? format, IFormatProvider? formatProvider) => Text;

        public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider)
        {
            if (destination.Length < Text.Length)
            {
                charsWritten = 0;
                return false;
            }

            Text.CopyTo(destination);
            charsWritten = Text.Length;
            return true;
        }
    }

    private sealed class CultureRecordingFormatter : IValidationMessageFormatter
    {
        public CultureInfo? Culture { get; private set; }

        public string? GetTemplate(RuleDescriptor rule, CultureInfo culture)
        {
            Culture = culture;
            return null;
        }
    }
}
