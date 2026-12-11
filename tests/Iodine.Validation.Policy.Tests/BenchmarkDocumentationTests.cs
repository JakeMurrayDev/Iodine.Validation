using System.Globalization;
using System.Text.RegularExpressions;

namespace Iodine.Validation.Policy.Tests;

public partial class BenchmarkDocumentationTests
{
    private const string BenchmarksPath = "docs/benchmarks.md";

    private static readonly string[] CopiesOfResults = ["README.md", "site/Iodine.Validation.Site/Pages/Home.razor"];

    private static readonly string[] ReproduceCommands = ["README.md", BenchmarksPath];

    [Fact]
    public void Copied_benchmark_figures_match_the_published_results()
    {
        List<(decimal Mean, long Allocated)> results = PublishedResults();
        results.Should().NotBeEmpty("{0} should have result tables", BenchmarksPath);

        var violations = new Violations();

        foreach (string copy in CopiesOfResults)
        {
            string[] lines = File.ReadAllLines(Path.Combine(Repository.Root, copy));
            for (int i = 0; i < lines.Length; i++)
            {
                foreach (Match figure in CopiedFigure().Matches(lines[i]))
                {
                    string time = figure.Groups["time"].Value;
                    long allocated = ParseBytes(figure.Groups["bytes"].Value);
                    if (!results.Any(r => Rounds(r.Mean, time) && r.Allocated == allocated))
                    {
                        violations.Add(
                            copy + ":" + (i + 1),
                            figure.Value + " matches no row of " + BenchmarksPath + ". Copy the figures from its result tables after a benchmark run (ADR 0019, 0033).");
                    }
                }
            }
        }

        violations.AssertNone("Copied benchmark figures");
    }

    [Fact]
    public void Reproduce_commands_run_every_published_benchmark_class()
    {
        string benchmarks = File.ReadAllText(Path.Combine(Repository.Root, BenchmarksPath));
        string[] classes = [.. ResultHeading().Matches(benchmarks).Select(m => m.Groups["class"].Value).Distinct(StringComparer.Ordinal)];
        classes.Should().NotBeEmpty("{0} should name each benchmark class in its result headings", BenchmarksPath);

        var violations = new Violations();

        foreach (string document in ReproduceCommands)
        {
            string text = File.ReadAllText(Path.Combine(Repository.Root, document));
            foreach (string benchmarkClass in classes)
            {
                if (!text.Contains("'*" + benchmarkClass + "*'", StringComparison.Ordinal))
                {
                    violations.Add(document, "the reproduce command's --filter leaves out '*" + benchmarkClass + "*', whose results " + BenchmarksPath + " publishes.");
                }
            }
        }

        violations.AssertNone("Benchmark reproduce commands");
    }

    private static List<(decimal Mean, long Allocated)> PublishedResults()
    {
        List<(decimal, long)> results = [];
        foreach (string line in File.ReadLines(Path.Combine(Repository.Root, BenchmarksPath)))
        {
            Match row = ResultRow().Match(line);
            if (row.Success)
            {
                decimal mean = decimal.Parse(row.Groups["mean"].Value.Replace(",", string.Empty, StringComparison.Ordinal), CultureInfo.InvariantCulture);
                string allocated = row.Groups["allocated"].Value.Trim();
                results.Add((mean, allocated == "-" ? 0 : ParseBytes(allocated.Replace(" B", string.Empty, StringComparison.Ordinal))));
            }
        }

        return results;
    }

    private static bool Rounds(decimal mean, string shown)
    {
        string digits = shown.Replace(",", string.Empty, StringComparison.Ordinal);
        int decimals = digits.Contains('.', StringComparison.Ordinal) ? digits.Length - digits.IndexOf('.', StringComparison.Ordinal) - 1 : 0;
        return Math.Round(mean, decimals, MidpointRounding.AwayFromZero).ToString("F" + decimals, CultureInfo.InvariantCulture) == digits;
    }

    private static long ParseBytes(string bytes) =>
        long.Parse(bytes.Replace(",", string.Empty, StringComparison.Ordinal), CultureInfo.InvariantCulture);

    [GeneratedRegex(@"^\| \w+ \| (?<mean>[\d,]+\.\d+) ns \| [^|]+ \| [^|]+ \| (?<allocated>[^|]+) \|$")]
    private static partial Regex ResultRow();

    [GeneratedRegex(@"(?<time>[\d,]+\.\d+) ns\s*[,·]\s*(?<bytes>[\d,]+) B")]
    private static partial Regex CopiedFigure();

    [GeneratedRegex(@"^### .*\(`(?<class>\w+Benchmarks)`", RegexOptions.Multiline)]
    private static partial Regex ResultHeading();
}
