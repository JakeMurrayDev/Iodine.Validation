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
        StringRules.Length("ab", 2, 4).Should().BeTrue();
        StringRules.Length("abcd", 2, 4).Should().BeTrue();
        StringRules.Length(null, 2, 4).Should().BeTrue();
        StringRules.Length("a", 2, 4).Should().BeFalse();
        StringRules.Length("abcde", 2, 4).Should().BeFalse();
    }

    [Fact]
    public void MinimumLength_includes_the_bound_and_passes_null()
    {
        StringRules.MinimumLength("abc", 3).Should().BeTrue();
        StringRules.MinimumLength(null, 3).Should().BeTrue();
        StringRules.MinimumLength("ab", 3).Should().BeFalse();
        StringRules.MinimumLength("", 1).Should().BeFalse();
    }

    [Fact]
    public void MaximumLength_includes_the_bound_and_passes_null()
    {
        StringRules.MaximumLength("abc", 3).Should().BeTrue();
        StringRules.MaximumLength("", 0).Should().BeTrue();
        StringRules.MaximumLength(null, 3).Should().BeTrue();
        StringRules.MaximumLength("abcd", 3).Should().BeFalse();
    }

    [Fact]
    public void Matches_uses_the_regular_expression_and_passes_null()
    {
        StringRules.Matches("AB-1234", SkuPattern()).Should().BeTrue();
        StringRules.Matches(null, SkuPattern()).Should().BeTrue();
        StringRules.Matches("ab-1234", SkuPattern()).Should().BeFalse();
        StringRules.Matches("abc", new Regex("c$", RegexOptions.RightToLeft)).Should().BeTrue();
        FluentActions.Invoking(() => StringRules.Matches("x", null!)).Should().ThrowExactly<ArgumentNullException>();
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
        StringRules.EmailAddress(value).Should().Be(expected);

    [Fact]
    public void EmailAddress_passes_null() => StringRules.EmailAddress(null).Should().BeTrue();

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
        StringRules.Url(value).Should().Be(expected);

    [Fact]
    public void Url_passes_null() => StringRules.Url(null).Should().BeTrue();

    [Fact]
    public void StartsWith_is_ordinal_and_passes_null()
    {
        StringRules.StartsWith("prefix-value", "prefix").Should().BeTrue();
        StringRules.StartsWith(null, "prefix").Should().BeTrue();
        StringRules.StartsWith("Prefix-value", "prefix").Should().BeFalse();
    }

    [Fact]
    public void EndsWith_is_ordinal_and_passes_null()
    {
        StringRules.EndsWith("value.json", ".json").Should().BeTrue();
        StringRules.EndsWith(null, ".json").Should().BeTrue();
        StringRules.EndsWith("value.JSON", ".json").Should().BeFalse();
    }

    [Fact]
    public void Contains_is_ordinal_and_passes_null()
    {
        StringRules.Contains("a needle here", "needle").Should().BeTrue();
        StringRules.Contains(null, "needle").Should().BeTrue();
        StringRules.Contains("a NEEDLE here", "needle").Should().BeFalse();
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
        AllocationAssert.Measure(() => s_sink = StringRules.Url(s_url)).Should().BeInRange(1, 512);
    }

    [Fact]
    public void Stubs_bind_to_string_chains()
    {
        Type expected = typeof(IRuleBuilder<Order, string>);
        StubBinding.BoundType(() => StubBinding.Chain<string>().Length(1, 2)).Should().Be(expected);
        StubBinding.BoundType(() => StubBinding.Chain<string>().MinimumLength(1)).Should().Be(expected);
        StubBinding.BoundType(() => StubBinding.Chain<string>().MaximumLength(1)).Should().Be(expected);
        StubBinding.BoundType(() => StubBinding.Chain<string>().Matches(SkuPattern())).Should().Be(expected);
        StubBinding.BoundType(() => StubBinding.Chain<string>().EmailAddress()).Should().Be(expected);
        StubBinding.BoundType(() => StubBinding.Chain<string>().Url()).Should().Be(expected);
        StubBinding.BoundType(() => StubBinding.Chain<string>().StartsWith("a")).Should().Be(expected);
        StubBinding.BoundType(() => StubBinding.Chain<string>().EndsWith("a")).Should().Be(expected);
        StubBinding.BoundType(() => StubBinding.Chain<string>().Contains("a")).Should().Be(expected);
        StubBinding.BoundType(() => StubBinding.Chain<string>().CreditCard()).Should().Be(expected);
        StubBinding.BoundType(() => StubBinding.Chain<string>().IsEnumName(typeof(Severity))).Should().Be(expected);
        StubBinding.BoundType(() => StubBinding.Chain<string>().IsEnumName(typeof(Severity), caseSensitive: false)).Should().Be(expected);
    }

    [GeneratedRegex("^[A-Z]{2}-[0-9]{4}$")]
    private static partial Regex SkuPattern();
}
