namespace Iodine.Validation.Tests.Results;

public class ValidationPathTests
{
    [Theory]
    [InlineData("", "City", "City")]
    [InlineData("Address", "", "Address")]
    [InlineData("", "", "")]
    [InlineData("Address", "City", "Address.City")]
    [InlineData("Lines", "[2]", "Lines[2]")]
    [InlineData("Lines", "[2].Sku", "Lines[2].Sku")]
    [InlineData("Settings", "[\"key\"]", "Settings[\"key\"]")]
    [InlineData("Order.Lines[1]", "Sku", "Order.Lines[1].Sku")]
    public void Combine_joins_with_a_dot_except_before_an_indexer(string parent, string child, string expected)
    {
        ValidationPath.Combine(parent, child).Should().Be(expected);
    }

    [Theory]
    [InlineData("Settings", "key", "Settings[\"key\"]")]
    [InlineData("Settings", "", "Settings[\"\"]")]
    [InlineData("Settings", "a\"b", "Settings[\"a\\\"b\"]")]
    [InlineData("Settings", "a\\b", "Settings[\"a\\\\b\"]")]
    [InlineData("", "k", "[\"k\"]")]
    public void Key_quotes_and_escapes_string_keys(string dictionary, string key, string expected)
    {
        ValidationPath.Key(dictionary, key).Should().Be(expected);
    }

    [Fact]
    public void Key_formats_other_keys_with_the_invariant_culture()
    {
        ValidationPath.Key("Ids", 42).Should().Be("Ids[42]");
        ValidationPath.Key("Ids", -7L).Should().Be("Ids[-7]");
        ValidationPath.Key("Flags", true).Should().Be("Flags[True]");
        ValidationPath.Key("Rates", 1.5).Should().Be("Rates[1.5]");
    }

    [Theory]
    [InlineData("Lines", 0, "Lines[0]")]
    [InlineData("Lines", 9, "Lines[9]")]
    [InlineData("Lines", 10, "Lines[10]")]
    [InlineData("Lines", 12345, "Lines[12345]")]
    [InlineData("Lines", int.MaxValue, "Lines[2147483647]")]
    [InlineData("", 3, "[3]")]
    [InlineData("Order.Lines", 1, "Order.Lines[1]")]
    public void Index_builds_an_element_path(string collection, int index, string expected)
    {
        ValidationPath.Index(collection, index).Should().Be(expected);
    }

    [Fact]
    public void Index_rejects_a_negative_index()
    {
        FluentActions.Invoking(() => ValidationPath.Index("Lines", -1)).Should().ThrowExactly<ArgumentOutOfRangeException>();
    }
}
