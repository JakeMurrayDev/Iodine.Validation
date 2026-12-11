using System.Globalization;

namespace Iodine.Validation.Tests.Results;

public class PathResolutionTests
{
    private static readonly string[] TrickyKeys =
        ["", "a", "ab", "Sku-1", "x\"y", "x\\\"y", "x\\\\\"y", "\\", "\\\\", "\"", "\"\"", "]", "[0]", "a.b", "ünïcödé", new string('k', 300), new string('"', 300)];

    private static bool s_found;

    private static int s_value;

    private static string? s_text;

    public static TheoryData<string> StringKeys() => [.. TrickyKeys];

    [Theory]
    [MemberData(nameof(StringKeys))]
    public void TryGetEntry_finds_each_string_key_by_the_segment_ValidationPath_Key_writes(string key)
    {
        foreach (IEnumerable<KeyValuePair<string, int>> entries in Shapes(TrickyKeyValues()))
        {
            ValidationPathResolution.TryGetEntry(entries, ValidationPath.Key(string.Empty, key), out int value)
                .Should().BeTrue(entries.GetType().Name + " should find " + key);
            value.Should().Be(Array.IndexOf(TrickyKeys, key));
        }
    }

    [Theory]
    [InlineData("")]
    [InlineData("[")]
    [InlineData("a")]
    [InlineData("[a]")]
    [InlineData("[\"a\"")]
    [InlineData("[\"a]")]
    [InlineData("[\"missing\"]")]
    [InlineData("[\"x\"y\"]")]
    [InlineData("[\"a\\b\"]")]
    [InlineData("[\"x\\\"]")]
    [InlineData("[\"x\\\\\"y\"]")]
    public void TryGetEntry_rejects_segments_that_no_key_formats_to(string segment)
    {
        foreach (IEnumerable<KeyValuePair<string, int>> entries in Shapes(TrickyKeyValues()))
        {
            ValidationPathResolution.TryGetEntry(entries, segment, out int value).Should().BeFalse(entries.GetType().Name + " should reject " + segment);
            value.Should().Be(0);
        }
    }

    [Fact]
    public void TryGetEntry_finds_keys_of_every_kind_ValidationPath_Key_formats()
    {
        Check(new Dictionary<int, string> { [0] = "zero", [-5] = "negative", [int.MaxValue] = "max" });
        Check(new Dictionary<Guid, string> { [Guid.Empty] = "empty", [new Guid("4b0c1a5e-2f7e-4c3a-9d1b-6a7e8f9a0b1c")] = "other" });
        Check(new Dictionary<DayOfWeek, string> { [DayOfWeek.Monday] = "monday", [DayOfWeek.Friday] = "friday" });
        Check(new Dictionary<double, string> { [1.5] = "one and a half", [-0.25] = "negative quarter" });
        Check(new Dictionary<object, string> { ["1"] = "string one", [1] = "int one", ["x\"y"] = "quoted" });
        Check(new Dictionary<Point, string> { [new Point(1, 2)] = "a", [new Point(3, 4)] = "b" });
        Check(new Dictionary<LongKey, string> { [new LongKey('a')] = "a", [new LongKey('b')] = "b" });

        static void Check<TKey>(Dictionary<TKey, string> dictionary)
            where TKey : notnull
        {
            IEnumerable<KeyValuePair<TKey, string>>[] shapes = [dictionary, new List<KeyValuePair<TKey, string>>(dictionary)];
            foreach (IEnumerable<KeyValuePair<TKey, string>> entries in shapes)
            {
                foreach (KeyValuePair<TKey, string> entry in dictionary)
                {
                    string segment = ValidationPath.Key(string.Empty, entry.Key);
                    ValidationPathResolution.TryGetEntry(entries, segment, out string? value).Should().BeTrue(typeof(TKey).Name + " should find " + segment);
                    value.Should().Be(entry.Value);
                }

                ValidationPathResolution.TryGetEntry(entries, "[missing]", out string? missing).Should().BeFalse();
                missing.Should().BeNull();
            }
        }
    }

    [Fact]
    public void TryGetEntry_does_not_allocate_for_string_keys()
    {
        var byString = new Dictionary<string, int>();
        var byStringWithoutSpanLookup = new Dictionary<string, int>(new OrdinalComparer());
        for (int i = 0; i < 1000; i++)
        {
            byString["k" + i.ToString(CultureInfo.InvariantCulture)] = i;
            byStringWithoutSpanLookup["k" + i.ToString(CultureInfo.InvariantCulture)] = i;
        }

        byString["x\"y"] = -1;
        string last = ValidationPath.Key(string.Empty, "k999");
        string escaped = ValidationPath.Key(string.Empty, "x\"y");

        AllocationAssert.NoAllocations(() => s_found = ValidationPathResolution.TryGetEntry(byString, last, out s_value));
        s_value.Should().Be(999);
        AllocationAssert.NoAllocations(() => s_found = ValidationPathResolution.TryGetEntry(byString, escaped, out s_value));
        s_value.Should().Be(-1);
        AllocationAssert.NoAllocations(() => s_found = ValidationPathResolution.TryGetEntry(byStringWithoutSpanLookup, last, out s_value));
        s_value.Should().Be(999);
        AllocationAssert.NoAllocations(() => s_found = ValidationPathResolution.TryGetEntry(byString, "[\"missing\"]", out s_value));
        s_found.Should().BeFalse();
    }

    [Fact]
    public void TryGetEntry_looks_string_keys_up_by_hash_instead_of_scanning()
    {
        var comparer = new CountingComparer();
        var byString = new Dictionary<string, int>(comparer);
        for (int i = 0; i < 1000; i++)
        {
            byString["k" + i.ToString(CultureInfo.InvariantCulture)] = i;
        }

        comparer.Comparisons = 0;
        comparer.SpanHashes = 0;
        ValidationPathResolution.TryGetEntry(byString, ValidationPath.Key(string.Empty, "k999"), out int value).Should().BeTrue();
        value.Should().Be(999);
        comparer.SpanHashes.Should().Be(1, "a key segment of a string-keyed dictionary is looked up by its hash, not found by a scan");
        comparer.Comparisons.Should().BeLessThan(5);
    }

    [Fact]
    public void TryGetElement_does_not_allocate_for_lists_and_arrays()
    {
        string[] array = ["a", "b", "c"];
        List<string> list = [.. array];

        AllocationAssert.NoAllocations(() => s_found = ValidationPathResolution.TryGetElement(array, 2, out s_text));
        s_text.Should().Be("c");
        AllocationAssert.NoAllocations(() => s_found = ValidationPathResolution.TryGetElement(list, 1, out s_text));
        s_text.Should().Be("b");
    }

    private static Dictionary<string, int> TrickyKeyValues()
    {
        var values = new Dictionary<string, int>();
        for (int i = 0; i < TrickyKeys.Length; i++)
        {
            values.Add(TrickyKeys[i], i);
        }

        return values;
    }

    /// <summary>
    /// Gets the entries in one shape for each branch of the search: a dictionary's span lookup, a dictionary whose comparer
    /// has none, and any other sequence.
    /// </summary>
    private static IEnumerable<KeyValuePair<string, int>>[] Shapes(Dictionary<string, int> values) =>
    [
        values,
        new Dictionary<string, int>(values, new OrdinalComparer()),
        new List<KeyValuePair<string, int>>(values),
    ];

    private sealed class OrdinalComparer : IEqualityComparer<string>
    {
        public bool Equals(string? x, string? y) => string.Equals(x, y, StringComparison.Ordinal);

        public int GetHashCode(string obj) => StringComparer.Ordinal.GetHashCode(obj);
    }

    private sealed class CountingComparer : IEqualityComparer<string>, IAlternateEqualityComparer<ReadOnlySpan<char>, string>
    {
        public int Comparisons { get; set; }

        public int SpanHashes { get; set; }

        public bool Equals(string? x, string? y)
        {
            Comparisons++;
            return string.Equals(x, y, StringComparison.Ordinal);
        }

        public int GetHashCode(string obj) => string.GetHashCode(obj.AsSpan());

        public bool Equals(ReadOnlySpan<char> alternate, string other)
        {
            Comparisons++;
            return alternate.SequenceEqual(other);
        }

        public int GetHashCode(ReadOnlySpan<char> alternate)
        {
            SpanHashes++;
            return string.GetHashCode(alternate);
        }

        public string Create(ReadOnlySpan<char> alternate) => alternate.ToString();
    }

    private readonly record struct Point(int X, int Y);

    /// <summary>
    /// A key that formats to more than the 64 characters <see cref="ValidationPath.Key{TKey}(string, TKey)"/> formats on
    /// the stack, so both sides fall back to <see cref="ToString()"/>.
    /// </summary>
    private readonly struct LongKey(char fill) : ISpanFormattable
    {
        public override string ToString() => new(fill, 100);

        public string ToString(string? format, IFormatProvider? formatProvider) => ToString();

        public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider)
        {
            if (destination.Length < 100)
            {
                charsWritten = 0;
                return false;
            }

            destination[..100].Fill(fill);
            charsWritten = 100;
            return true;
        }
    }
}
