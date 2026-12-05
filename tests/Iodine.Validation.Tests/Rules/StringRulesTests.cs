using System.Text.RegularExpressions;

namespace Iodine.Validation.Tests.Rules;

public partial class StringRulesTests
{
    private static readonly string s_email = "someone@example.com";
    private static readonly string s_url = "https://example.com/path?query=1";
    private static bool s_sink;

    [Fact]
    public void Length_includes_both_bounds_and_passes_null()
    {
        Assert.True(StringRules.Length("ab", 2, 4));
        Assert.True(StringRules.Length("abcd", 2, 4));
        Assert.True(StringRules.Length(null, 2, 4));
        Assert.False(StringRules.Length("a", 2, 4));
        Assert.False(StringRules.Length("abcde", 2, 4));
    }

    [Fact]
    public void MinimumLength_includes_the_bound_and_passes_null()
    {
        Assert.True(StringRules.MinimumLength("abc", 3));
        Assert.True(StringRules.MinimumLength(null, 3));
        Assert.False(StringRules.MinimumLength("ab", 3));
        Assert.False(StringRules.MinimumLength("", 1));
    }

    [Fact]
    public void MaximumLength_includes_the_bound_and_passes_null()
    {
        Assert.True(StringRules.MaximumLength("abc", 3));
        Assert.True(StringRules.MaximumLength("", 0));
        Assert.True(StringRules.MaximumLength(null, 3));
        Assert.False(StringRules.MaximumLength("abcd", 3));
    }

    [Fact]
    public void Matches_uses_the_regular_expression_and_passes_null()
    {
        Assert.True(StringRules.Matches("AB-1234", SkuPattern()));
        Assert.True(StringRules.Matches(null, SkuPattern()));
        Assert.False(StringRules.Matches("ab-1234", SkuPattern()));
        Assert.True(StringRules.Matches("abc", new Regex("c$", RegexOptions.RightToLeft)));
        Assert.Throws<ArgumentNullException>(() => StringRules.Matches("x", null!));
    }

    [Theory]
    [InlineData("someone@example.com", true)]
    [InlineData("a@b", true)]
    [InlineData("someone", false)]
    [InlineData("@example.com", false)]
    [InlineData("someone@", false)]
    [InlineData("a@b@c", false)]
    [InlineData("", false)]
    public void EmailAddress_requires_one_inner_at_sign(string value, bool expected) =>
        Assert.Equal(expected, StringRules.EmailAddress(value));

    [Fact]
    public void EmailAddress_passes_null() => Assert.True(StringRules.EmailAddress(null));

    [Theory]
    [InlineData("https://example.com", true)]
    [InlineData("http://example.com/a?b=c#d", true)]
    [InlineData("HTTPS://EXAMPLE.COM", true)]
    [InlineData("ftp://example.com", false)]
    [InlineData("example.com", false)]
    [InlineData("/relative/path", false)]
    [InlineData("http://", false)]
    [InlineData("", false)]
    public void Url_requires_an_absolute_http_or_https_url(string value, bool expected) =>
        Assert.Equal(expected, StringRules.Url(value));

    [Fact]
    public void Url_passes_null() => Assert.True(StringRules.Url(null));

    [Fact]
    public void StartsWith_is_ordinal_and_passes_null()
    {
        Assert.True(StringRules.StartsWith("prefix-value", "prefix"));
        Assert.True(StringRules.StartsWith(null, "prefix"));
        Assert.False(StringRules.StartsWith("Prefix-value", "prefix"));
    }

    [Fact]
    public void EndsWith_is_ordinal_and_passes_null()
    {
        Assert.True(StringRules.EndsWith("value.json", ".json"));
        Assert.True(StringRules.EndsWith(null, ".json"));
        Assert.False(StringRules.EndsWith("value.JSON", ".json"));
    }

    [Fact]
    public void Contains_is_ordinal_and_passes_null()
    {
        Assert.True(StringRules.Contains("a needle here", "needle"));
        Assert.True(StringRules.Contains(null, "needle"));
        Assert.False(StringRules.Contains("a NEEDLE here", "needle"));
    }

    [Fact]
    public void Rules_do_not_allocate_on_valid_input()
    {
        Regex pattern = SkuPattern();
        AllocationAssert.NoAllocations(() => s_sink = StringRules.Length(s_email, 1, 100));
        AllocationAssert.NoAllocations(() => s_sink = StringRules.MinimumLength(s_email, 3));
        AllocationAssert.NoAllocations(() => s_sink = StringRules.MaximumLength(s_email, 100));
        AllocationAssert.NoAllocations(() => s_sink = StringRules.Matches("AB-1234", pattern));
        AllocationAssert.NoAllocations(() => s_sink = StringRules.EmailAddress(s_email));
        AllocationAssert.NoAllocations(() => s_sink = StringRules.StartsWith(s_email, "some"));
        AllocationAssert.NoAllocations(() => s_sink = StringRules.EndsWith(s_email, ".com"));
        AllocationAssert.NoAllocations(() => s_sink = StringRules.Contains(s_email, "@example"));
    }

    [Fact]
    public void Url_allocates_only_its_parsed_uri_on_valid_input()
    {
        AllocationAssert.NoAllocations(() => s_sink = StringRules.Url(null));
        AllocationAssert.NoAllocations(() => s_sink = StringRules.Url("example.com"));
        Assert.InRange(AllocationAssert.Measure(() => s_sink = StringRules.Url(s_url)), 1, 512);
    }

    [Fact]
    public void Stubs_bind_to_string_chains()
    {
        Type expected = typeof(IRuleBuilder<Order, string>);
        Assert.Equal(expected, StubBinding.BoundType(() => StubBinding.Chain<string>().Length(1, 2)));
        Assert.Equal(expected, StubBinding.BoundType(() => StubBinding.Chain<string>().MinimumLength(1)));
        Assert.Equal(expected, StubBinding.BoundType(() => StubBinding.Chain<string>().MaximumLength(1)));
        Assert.Equal(expected, StubBinding.BoundType(() => StubBinding.Chain<string>().Matches(SkuPattern())));
        Assert.Equal(expected, StubBinding.BoundType(() => StubBinding.Chain<string>().EmailAddress()));
        Assert.Equal(expected, StubBinding.BoundType(() => StubBinding.Chain<string>().Url()));
        Assert.Equal(expected, StubBinding.BoundType(() => StubBinding.Chain<string>().StartsWith("a")));
        Assert.Equal(expected, StubBinding.BoundType(() => StubBinding.Chain<string>().EndsWith("a")));
        Assert.Equal(expected, StubBinding.BoundType(() => StubBinding.Chain<string>().Contains("a")));
    }

    [GeneratedRegex("^[A-Z]{2}-[0-9]{4}$")]
    private static partial Regex SkuPattern();
}
