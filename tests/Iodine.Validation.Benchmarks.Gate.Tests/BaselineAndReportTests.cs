namespace Iodine.Validation.Benchmarks.Gate.Tests;

public sealed class BaselineAndReportTests
{
    private const string Report = """
        {
          "Title": "Iodine.Validation.Benchmarks.FlatValidBenchmarks-20261206",
          "HostEnvironmentInfo": {
            "BenchmarkDotNetVersion": "0.16.0-preview.2",
            "OsVersion": "macOS 27.2.1",
            "ProcessorName": "Apple M5 Pro",
            "RuntimeVersion": ".NET 11.0.0",
            "Architecture": "Arm64"
          },
          "Benchmarks": [
            {
              "Type": "FlatValidBenchmarks",
              "Method": "HandWritten",
              "FullName": "Iodine.Validation.Benchmarks.FlatValidBenchmarks.HandWritten",
              "Statistics": { "Mean": 4.5, "Median": 4.4 },
              "Memory": { "BytesAllocatedPerOperation": 0 }
            },
            {
              "Type": "FlatValidBenchmarks",
              "Method": "Iodine",
              "FullName": "Iodine.Validation.Benchmarks.FlatValidBenchmarks.Iodine",
              "Statistics": { "Mean": 4.7, "Median": 4.62 },
              "Memory": { "BytesAllocatedPerOperation": 0 }
            }
          ]
        }
        """;

    [Fact]
    public void Reads_medians_and_allocations_from_a_BenchmarkDotNet_report()
    {
        BenchmarkRun run = BenchmarkRun.Parse(Report);

        run.Environment.Should().Be("Apple M5 Pro, macOS 27.2.1, .NET 11.0.0 Arm64, BenchmarkDotNet 0.16.0-preview.2");
        run.Measurements.Should().Equal(
            new BenchmarkMeasurement("FlatValidBenchmarks", "HandWritten", 4.4, 0),
            new BenchmarkMeasurement("FlatValidBenchmarks", "Iodine", 4.62, 0));
    }

    [Fact]
    public void A_benchmark_without_statistics_is_rejected()
    {
        const string failed = """
            { "HostEnvironmentInfo": {}, "Benchmarks": [ { "Type": "T", "Method": "M", "FullName": "N.T.M", "Statistics": null } ] }
            """;

        Action parse = () => BenchmarkRun.Parse(failed);

        parse.Should().Throw<GateException>().WithMessage("*N.T.M*no statistics*");
    }

    [Fact]
    public void Reads_every_report_in_a_results_directory()
    {
        string directory = Directory.CreateTempSubdirectory("iodine-gate-").FullName;
        try
        {
            File.WriteAllText(Path.Combine(directory, "A-report-full-compressed.json"), Report);
            File.WriteAllText(Path.Combine(directory, "A-report-github.md"), "ignored");

            BenchmarkRun.ReadDirectory(directory).Measurements.Should().HaveCount(2);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void A_results_directory_without_reports_is_rejected()
    {
        string directory = Directory.CreateTempSubdirectory("iodine-gate-").FullName;
        try
        {
            Action read = () => BenchmarkRun.ReadDirectory(directory);

            read.Should().Throw<GateException>().WithMessage("*--exporters json*");
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void A_baseline_round_trips_through_its_json()
    {
        Baseline baseline = Baseline.FromRun(BenchmarkRun.Parse(Report), "Iodine");

        Baseline parsed = Baseline.Parse(baseline.Write());

        parsed.Environment.Should().Be(baseline.Environment);
        parsed.Entries.Should().Equal(new BaselineEntry("FlatValidBenchmarks.Iodine", 4.62, 4.4, 0));
        parsed.Entries[0].Ratio.Should().BeApproximately(1.05, 0.0001);
    }

    [Fact]
    public void The_committed_baseline_is_readable_and_gates_the_scenario_benchmarks()
    {
        string path = Path.Combine(RepositoryRoot(), "benchmarks", "baseline", "baseline.json");

        Baseline baseline = Baseline.Parse(File.ReadAllText(path));

        baseline.Entries.Select(e => e.Key).Should().Contain(
            [
                "FlatValidBenchmarks.Iodine",
                "FlatInvalidBenchmarks.Iodine",
                "NestedValidBenchmarks.Iodine",
                "IsValidBenchmarks.Iodine_IsValid_Flat",
                "IsValidBenchmarks.Iodine_IsValid_Nested",
            ]);
        baseline.Entries.Should().OnlyContain(e => e.MedianNanoseconds > 0 && e.ReferenceMedianNanoseconds > 0);
    }

    [Fact]
    public void CI_only_reports_benchmark_timing_because_hosted_runner_CPUs_change_the_ratios()
    {
        string workflow = File.ReadAllText(Path.Combine(RepositoryRoot(), ".github", "workflows", "ci.yml"));

        workflow.Should().Contain("Iodine.Validation.Benchmarks.Gate --")
            .And.Contain("--timing report-only");
    }

    [Fact]
    public void Adding_the_benchmarks_label_to_a_pull_request_starts_CI()
    {
        string workflow = File.ReadAllText(Path.Combine(RepositoryRoot(), ".github", "workflows", "ci.yml"));

        workflow.Should().Contain("types: [opened, synchronize, reopened, labeled]")
            .And.Contain("contains(github.event.pull_request.labels.*.name, 'benchmarks')");
    }

    private static string RepositoryRoot()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Iodine.Validation.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("Repository root not found.");
    }
}
