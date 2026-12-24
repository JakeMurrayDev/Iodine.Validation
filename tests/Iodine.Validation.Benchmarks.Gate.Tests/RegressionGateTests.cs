namespace Iodine.Validation.Benchmarks.Gate.Tests;

public sealed class RegressionGateTests
{
    private static readonly GateOptions Options = new();

    [Fact]
    public void Only_Iodine_benchmarks_with_a_hand_written_reference_are_gated()
    {
        Baseline baseline = Runs.FlatBaseline();

        baseline.Entries.Should().ContainSingle().Which.Key.Should().Be("FlatValidBenchmarks.Iodine");
    }

    [Fact]
    public void Unchanged_results_pass()
    {
        IReadOnlyList<Finding> findings = RegressionGate.Compare(Runs.FlatBaseline(), [Runs.Flat(10, 10.5)], Options);

        findings.Should().ContainSingle().Which.Verdict.Should().Be(Verdict.Pass);
        RegressionGate.ExitCode(findings).Should().Be(RegressionGate.PassExitCode);
    }

    [Fact]
    public void A_slowdown_in_a_single_run_is_only_a_suspect()
    {
        IReadOnlyList<Finding> findings = RegressionGate.Compare(Runs.FlatBaseline(), [Runs.Flat(10, 12)], Options);

        findings.Single().Verdict.Should().Be(Verdict.Suspect);
        RegressionGate.ExitCode(findings).Should().Be(RegressionGate.SuspectExitCode);
        RegressionGate.SuspectFilters(findings).Should().Equal("*.FlatValidBenchmarks.HandWritten", "*.FlatValidBenchmarks.Iodine");
    }

    [Fact]
    public void A_slowdown_that_reproduces_fails()
    {
        IReadOnlyList<Finding> findings = RegressionGate.Compare(Runs.FlatBaseline(), [Runs.Flat(10, 12), Runs.Flat(10, 11.5)], Options);

        findings.Single().Verdict.Should().Be(Verdict.Regression);
        RegressionGate.ExitCode(findings).Should().Be(RegressionGate.FailExitCode);
    }

    [Fact]
    public void A_slowdown_that_does_not_reproduce_is_noise()
    {
        IReadOnlyList<Finding> findings = RegressionGate.Compare(Runs.FlatBaseline(), [Runs.Flat(10, 12), Runs.Flat(10, 10.2)], Options);

        findings.Single().Verdict.Should().Be(Verdict.NotReproduced);
        RegressionGate.ExitCode(findings).Should().Be(RegressionGate.PassExitCode);
    }

    [Fact]
    public void Times_are_compared_relative_to_the_hand_written_reference_of_the_same_run()
    {
        IReadOnlyList<Finding> findings = RegressionGate.Compare(Runs.FlatBaseline(), [Runs.Flat(20, 21), Runs.Flat(20, 21)], Options);

        findings.Single().Verdict.Should().Be(Verdict.Pass);
    }

    [Fact]
    public void Slowdowns_below_the_noise_floor_pass()
    {
        Baseline baseline = Runs.FlatBaseline(handWritten: 2, iodine: 2);

        IReadOnlyList<Finding> findings = RegressionGate.Compare(baseline, [Runs.Flat(2, 2.4), Runs.Flat(2, 2.4)], Options);

        findings.Single().Verdict.Should().Be(Verdict.Pass);
    }

    [Fact]
    public void Any_new_allocation_fails_at_once()
    {
        IReadOnlyList<Finding> findings = RegressionGate.Compare(Runs.FlatBaseline(), [Runs.Flat(10, 10, allocated: 24)], Options);

        findings.Single().Verdict.Should().Be(Verdict.Regression);
        findings.Single().AllocatedBytes.Should().Be(24);
        RegressionGate.ExitCode(findings).Should().Be(RegressionGate.FailExitCode);
    }

    [Fact]
    public void Fewer_allocations_or_a_reproducible_speedup_are_improvements()
    {
        RegressionGate.Compare(Runs.FlatBaseline(allocated: 152), [Runs.Flat(10, 10, allocated: 120)], Options)
            .Single().Verdict.Should().Be(Verdict.Improved);
        RegressionGate.Compare(Runs.FlatBaseline(), [Runs.Flat(10, 8)], Options)
            .Single().Verdict.Should().Be(Verdict.Improved);
    }

    [Fact]
    public void A_gated_benchmark_missing_from_every_run_fails()
    {
        var run = new BenchmarkRun("test machine", [new BenchmarkMeasurement("FlatValidBenchmarks", "HandWritten", 10, 0)]);

        IReadOnlyList<Finding> findings = RegressionGate.Compare(Runs.FlatBaseline(), [run], Options);

        findings.Single().Verdict.Should().Be(Verdict.Missing);
        RegressionGate.ExitCode(findings).Should().Be(RegressionGate.FailExitCode);
    }

    [Fact]
    public void A_rerun_of_the_suspects_only_confirms_them_without_losing_the_others()
    {
        var nested = new BenchmarkRun(
            "test machine",
            [
                new BenchmarkMeasurement("FlatValidBenchmarks", "HandWritten", 10, 0),
                new BenchmarkMeasurement("FlatValidBenchmarks", "Iodine", 10, 0),
                new BenchmarkMeasurement("IsValidBenchmarks", "HandWritten_Nested", 10, 0),
                new BenchmarkMeasurement("IsValidBenchmarks", "Iodine_IsValid_Nested", 10, 0),
            ]);
        Baseline baseline = Baseline.FromRun(nested, "Iodine");
        var first = new BenchmarkRun(
            "test machine",
            [
                new BenchmarkMeasurement("FlatValidBenchmarks", "HandWritten", 10, 0),
                new BenchmarkMeasurement("FlatValidBenchmarks", "Iodine", 10, 0),
                new BenchmarkMeasurement("IsValidBenchmarks", "HandWritten_Nested", 10, 0),
                new BenchmarkMeasurement("IsValidBenchmarks", "Iodine_IsValid_Nested", 13, 0),
            ]);
        var rerun = new BenchmarkRun(
            "test machine",
            [
                new BenchmarkMeasurement("IsValidBenchmarks", "HandWritten_Nested", 10, 0),
                new BenchmarkMeasurement("IsValidBenchmarks", "Iodine_IsValid_Nested", 13, 0),
            ]);

        IReadOnlyList<Finding> findings = RegressionGate.Compare(baseline, [first, rerun], Options);

        findings.Select(f => (f.Key, f.Verdict)).Should().Equal(
            ("FlatValidBenchmarks.Iodine", Verdict.Pass),
            ("IsValidBenchmarks.Iodine_IsValid_Nested", Verdict.Regression));
    }

    [Fact]
    public void Benchmarks_missing_from_the_baseline_are_reported_but_do_not_fail()
    {
        var run = new BenchmarkRun(
            "test machine",
            [
                new BenchmarkMeasurement("FlatValidBenchmarks", "HandWritten", 10, 0),
                new BenchmarkMeasurement("FlatValidBenchmarks", "Iodine", 10, 0),
                new BenchmarkMeasurement("FlatValidBenchmarks", "Iodine_Other", 10, 0),
                new BenchmarkMeasurement("FlatValidBenchmarks", "HandWritten_Other", 10, 0),
            ]);

        IReadOnlyList<Finding> findings = RegressionGate.Compare(Runs.FlatBaseline(), [run], Options);

        findings.Should().Contain(f => f.Key == "FlatValidBenchmarks.Iodine_Other" && f.Verdict == Verdict.New);
        RegressionGate.ExitCode(findings).Should().Be(RegressionGate.PassExitCode);
    }

    [Fact]
    public void Report_only_timing_lists_a_slowdown_without_failing_or_asking_for_a_rerun()
    {
        GateOptions reportOnly = Options with { TimingReportOnly = true };

        IReadOnlyList<Finding> findings = RegressionGate.Compare(Runs.FlatBaseline(), [Runs.Flat(10, 12.6)], reportOnly);

        findings.Single().Verdict.Should().Be(Verdict.Slower);
        findings.Single().Fails.Should().BeFalse();
        RegressionGate.ExitCode(findings).Should().Be(RegressionGate.PassExitCode);
        RegressionGate.SuspectFilters(findings).Should().BeEmpty();
    }

    [Fact]
    public void Report_only_timing_still_fails_a_new_allocation_and_a_missing_benchmark()
    {
        GateOptions reportOnly = Options with { TimingReportOnly = true };
        var missing = new BenchmarkRun("test machine", [new BenchmarkMeasurement("FlatValidBenchmarks", "HandWritten", 10, 0)]);

        RegressionGate.Compare(Runs.FlatBaseline(), [Runs.Flat(10, 12.6, allocated: 24)], reportOnly)
            .Single().Verdict.Should().Be(Verdict.Regression);
        RegressionGate.Compare(Runs.FlatBaseline(), [missing], reportOnly)
            .Single().Verdict.Should().Be(Verdict.Missing);
    }

    [Fact]
    public void The_markdown_report_says_when_timing_is_report_only()
    {
        GateOptions reportOnly = Options with { TimingReportOnly = true };
        Baseline baseline = Runs.FlatBaseline();
        IReadOnlyList<Finding> findings = RegressionGate.Compare(baseline, [Runs.Flat(10, 12.6)], reportOnly);

        string report = RegressionGate.FormatMarkdown(baseline, findings, reportOnly);

        report.Should().Contain("Timing is report-only on this machine")
            .And.Contain("| FlatValidBenchmarks.Iodine | Slower | 1.000 | 1.260 | 0 B | 0 B |");
    }

    [Fact]
    public void The_markdown_report_lists_every_finding()
    {
        Baseline baseline = Runs.FlatBaseline();
        IReadOnlyList<Finding> findings = RegressionGate.Compare(baseline, [Runs.Flat(10, 10, allocated: 24)], Options);

        string report = RegressionGate.FormatMarkdown(baseline, findings, Options);

        report.Should().Contain("| FlatValidBenchmarks.Iodine | Regression | 1.000 | 1.000 | 0 B | 24 B |");
    }
}
