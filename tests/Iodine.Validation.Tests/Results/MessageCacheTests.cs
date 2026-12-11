using System.Globalization;

namespace Iodine.Validation.Tests.Results;

public class MessageCacheTests
{
    private const string NotEmptyTemplate = "{DisplayName} must not be empty.";

    private static string? s_message;

    private static bool s_formatted;

    private static long StringSize(int length) => (22 + (2L * length) + 7) & ~7L;

    private static RuleDescriptor NotEmpty() => TestRules.Create("NotEmpty", template: NotEmptyTemplate, displayName: "Email");

    [Fact]
    public void Repeated_FormatMessage_returns_the_cached_message_and_allocates_nothing()
    {
        var error = new ValidationError("Email", NotEmpty());
        string first = error.FormatMessage();

        AllocationAssert.NoAllocations(() => s_message = error.FormatMessage());

        first.Should().Be("Email must not be empty.");
        s_message.Should().BeSameAs(first);
    }

    [Fact]
    public void Errors_at_other_paths_share_the_message_of_their_rule()
    {
        RuleDescriptor rule = NotEmpty();
        string first = new ValidationError("Lines[0].Email", rule).FormatMessage();

        new ValidationError("Lines[7].Email", rule).FormatMessage().Should().BeSameAs(first);
    }

    [Fact]
    public void A_formatter_template_is_cached_and_a_changed_template_replaces_it()
    {
        RuleDescriptor rule = NotEmpty();
        var error = new ValidationError("Email", rule);
        var english = new DictionaryMessageFormatter(new Dictionary<string, string> { ["NotEmpty_Error"] = "{DisplayName} is required." });
        var french = new DictionaryMessageFormatter(new Dictionary<string, string> { ["NotEmpty_Error"] = "{DisplayName} est obligatoire." });

        error.FormatMessage(english).Should().Be("Email is required.");
        AllocationAssert.NoAllocations(() => s_message = error.FormatMessage(english));
        s_message.Should().Be("Email is required.");

        error.FormatMessage(french).Should().Be("Email est obligatoire.");
        error.FormatMessage(english).Should().Be("Email is required.");
        error.FormatMessage().Should().Be("Email must not be empty.");
    }

    [Fact]
    public void A_message_of_strings_only_is_cached_for_a_culture_that_is_not_read_only()
    {
        var error = new ValidationError("Email", NotEmpty());
        var culture = new CultureInfo("fr-FR");
        culture.IsReadOnly.Should().BeFalse();

        string first = error.FormatMessage(culture: culture);
        AllocationAssert.NoAllocations(() => s_message = error.FormatMessage(culture: CultureInfo.CurrentUICulture));

        s_message.Should().BeSameAs(first);
    }

    [Fact]
    public void A_message_with_a_number_is_cached_per_read_only_culture_and_formatted_per_culture()
    {
        RuleDescriptor rule = TestRules.Create("Max", template: "{DisplayName} must be at most {Max}.", args: [new RuleArg("Max", 1.5)], displayName: "Rate");
        var error = new ValidationError("Rate", rule);
        CultureInfo german = CultureInfo.GetCultureInfo("de-DE");

        error.FormatMessage(culture: german).Should().Be("Rate must be at most 1,5.");
        AllocationAssert.NoAllocations(() => s_message = error.FormatMessage(culture: german));
        s_message.Should().Be("Rate must be at most 1,5.");

        error.FormatMessage().Should().Be("Rate must be at most 1.5.");
        error.FormatMessage(culture: german).Should().Be("Rate must be at most 1,5.");
    }

    [Fact]
    public void A_message_with_a_number_is_formatted_every_time_for_a_culture_that_is_not_read_only()
    {
        RuleDescriptor rule = TestRules.Create("Max", template: "at most {Max}", args: [new RuleArg("Max", 1.5)]);
        var error = new ValidationError("Rate", rule);
        var culture = new CultureInfo("de-DE");

        error.FormatMessage(culture: culture).Should().Be("at most 1,5");
        culture.NumberFormat.NumberDecimalSeparator = "_";

        error.FormatMessage(culture: culture).Should().Be("at most 1_5", "a culture that can change is never cached");
    }

    [Fact]
    public void A_message_with_a_reference_type_argument_is_formatted_every_time()
    {
        var counter = new Counter();
        RuleDescriptor rule = TestRules.Create("Count", template: "seen {Count}", args: [new RuleArg("Count", counter)]);
        var error = new ValidationError("X", rule);

        error.FormatMessage().Should().Be("seen 1");
        error.FormatMessage().Should().Be("seen 2");
    }

    [Fact]
    public void PropertyValue_is_formatted_for_each_error_and_allocates_only_the_message()
    {
        RuleDescriptor rule = TestRules.Create("Range", template: "{PropertyValue} is out of range.");
        var five = new ValidationError("Qty", rule, 5);
        var nine = new ValidationError("Qty", rule, 9);

        five.FormatMessage().Should().Be("5 is out of range.");
        nine.FormatMessage().Should().Be("9 is out of range.");

        long allocated = AllocationAssert.Measure(() => s_message = five.FormatMessage());

        allocated.Should().Be(StringSize("5 is out of range.".Length));
        s_message.Should().Be("5 is out of range.");
    }

    [Fact]
    public void A_cached_message_without_an_attempted_value_is_not_used_for_an_error_with_one()
    {
        RuleDescriptor rule = TestRules.Create("Range", template: "{PropertyValue} is out of range.");

        new ValidationError("Qty", rule).FormatMessage().Should().Be("{PropertyValue} is out of range.");
        new ValidationError("Qty", rule).FormatMessage().Should().Be("{PropertyValue} is out of range.");
        new ValidationError("Qty", rule, 3).FormatMessage().Should().Be("3 is out of range.");
    }

    [Fact]
    public void An_attempted_value_the_template_does_not_read_does_not_prevent_caching()
    {
        RuleDescriptor rule = NotEmpty();
        string first = new ValidationError("Email", rule, "a").FormatMessage();

        new ValidationError("Email", rule, "b").FormatMessage().Should().BeSameAs(first);
    }

    [Fact]
    public void Concurrent_formatting_with_alternating_cultures_and_templates_is_always_correct()
    {
        RuleDescriptor rule = TestRules.Create("Max", template: "{DisplayName} ≤ {Max}", args: [new RuleArg("Max", 2.5)], displayName: "Rate");
        var error = new ValidationError("Rate", rule);
        CultureInfo german = CultureInfo.GetCultureInfo("de-DE");
        var formatter = new DictionaryMessageFormatter(new Dictionary<string, string> { ["Max_Error"] = "max {Max} for {DisplayName}" });
        int wrong = 0;

        Parallel.For(0, 20_000, i =>
        {
            (string message, string expected) = (i % 4) switch
            {
                0 => (error.FormatMessage(), "Rate ≤ 2.5"),
                1 => (error.FormatMessage(culture: german), "Rate ≤ 2,5"),
                2 => (error.FormatMessage(formatter), "max 2.5 for Rate"),
                _ => (error.FormatMessage(formatter, german), "max 2,5 for Rate"),
            };

            if (message != expected)
            {
                Interlocked.Increment(ref wrong);
            }
        });

        wrong.Should().Be(0);
    }

    [Fact]
    public void TryFormatMessage_writes_the_same_text_without_allocating()
    {
        RuleDescriptor rule = TestRules.Create("Range", template: "{DisplayName}: {PropertyValue} > {Max}", args: [new RuleArg("Max", 10)], displayName: "Qty");
        var error = new ValidationError("Qty", rule, 12);
        var notEmpty = new ValidationError("Email", NotEmpty());
        notEmpty.FormatMessage();
        char[] buffer = new char[64];
        int written = 0;
        int cachedWritten = 0;

        AllocationAssert.NoAllocations(() =>
        {
            s_formatted = error.TryFormatMessage(buffer, out written);
            s_formatted &= notEmpty.TryFormatMessage(buffer.AsSpan(32), out cachedWritten);
        });

        s_formatted.Should().BeTrue();
        new string(buffer, 0, written).Should().Be(error.FormatMessage());
        new string(buffer, 32, cachedWritten).Should().Be("Email must not be empty.");
    }

    [Fact]
    public void TryFormatMessage_returns_false_when_the_destination_is_too_small()
    {
        RuleDescriptor rule = TestRules.Create("Range", template: "{DisplayName}: {PropertyValue} > {Max}", args: [new RuleArg("Max", 10)], displayName: "Qty");
        var error = new ValidationError("Qty", rule, 12);
        var notEmpty = new ValidationError("Email", NotEmpty());
        notEmpty.FormatMessage();

        error.TryFormatMessage(new char[8], out int written).Should().BeFalse();
        written.Should().Be(0);
        notEmpty.TryFormatMessage(new char[8], out int cachedWritten).Should().BeFalse();
        cachedWritten.Should().Be(0);
        new ValidationError("X", TestRules.Create("Plain", template: "no placeholders")).TryFormatMessage(new char[3], out _).Should().BeFalse();
    }

    private sealed class Counter
    {
        private int _count;

        public override string ToString() => (++_count).ToString(CultureInfo.InvariantCulture);
    }
}
