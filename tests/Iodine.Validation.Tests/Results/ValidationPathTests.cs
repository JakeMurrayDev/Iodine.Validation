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
        Assert.Equal(expected, ValidationPath.Combine(parent, child));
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
        Assert.Equal(expected, ValidationPath.Index(collection, index));
    }

    [Fact]
    public void Index_rejects_a_negative_index()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ValidationPath.Index("Lines", -1));
    }
}
