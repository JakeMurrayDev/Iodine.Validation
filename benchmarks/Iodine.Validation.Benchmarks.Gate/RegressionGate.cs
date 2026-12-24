using System.Globalization;
using System.Text;

namespace Iodine.Validation.Benchmarks.Gate;

/// <summary>
/// Compares benchmark runs with a stored <see cref="Baseline"/> (ADR 0033).
/// </summary>
/// <remarks>
/// Times are compared as each benchmark's median over the median of its hand-written reference from the same run, so a
/// baseline measured on one machine stays meaningful on another and machine-wide slowdowns cancel out. A slowdown fails
/// only when it exceeds <see cref="GateOptions.Threshold"/> and <see cref="GateOptions.NoiseFloorNanoseconds"/> in every
/// run and has been seen in <see cref="GateOptions.RequiredConfirmations"/> runs. Allocations are deterministic, so any
/// increase fails at once. With <see cref="GateOptions.TimingReportOnly"/>, a slowdown is reported as
/// <see cref="Verdict.Slower"/> and nothing but allocations and missing benchmarks fails (ADR 0041).
/// </remarks>
public static class RegressionGate
{
    /// <summary>
    /// The process exit code when the gate passes.
    /// </summary>
    public const int PassExitCode = 0;

    /// <summary>
    /// The process exit code when the gate fails.
    /// </summary>
    public const int FailExitCode = 1;

    /// <summary>
    /// The process exit code when no benchmark fails but some are suspects that need another run.
    /// </summary>
    public const int SuspectExitCode = 3;

    /// <summary>
    /// Compares <paramref name="runs"/> with <paramref name="baseline"/>.
    /// </summary>
    /// <param name="baseline">The stored baseline.</param>
    /// <param name="runs">One or more runs; later runs may cover only the suspects of earlier ones.</param>
    /// <param name="options">The thresholds.</param>
    /// <returns>One finding per gated benchmark, ordered by key.</returns>
    public static IReadOnlyList<Finding> Compare(Baseline baseline, IReadOnlyList<BenchmarkRun> runs, GateOptions options)
    {
        ArgumentNullException.ThrowIfNull(baseline);
        ArgumentNullException.ThrowIfNull(runs);
        ArgumentNullException.ThrowIfNull(options);

        var findings = new List<Finding>();
        foreach (BaselineEntry entry in baseline.Entries)
        {
            findings.Add(Judge(entry, runs, options));
        }

        var known = new HashSet<string>(baseline.Entries.Select(e => e.Key), StringComparer.Ordinal);
        foreach (BenchmarkMeasurement subject in runs.SelectMany(r => r.Subjects(options.SubjectPrefix)))
        {
            if (known.Add(subject.Key))
            {
                findings.Add(new Finding(
                    subject.Key, Verdict.New, double.NaN, [], -1, subject.AllocatedBytes, "Not in the baseline; run the gate's update command to start gating it."));
            }
        }

        findings.Sort((a, b) => string.CompareOrdinal(a.Key, b.Key));
        return findings;
    }

    /// <summary>
    /// Returns the process exit code for <paramref name="findings"/>.
    /// </summary>
    /// <param name="findings">The findings of <see cref="Compare"/>.</param>
    /// <returns><see cref="FailExitCode"/>, <see cref="SuspectExitCode"/> or <see cref="PassExitCode"/>.</returns>
    public static int ExitCode(IReadOnlyList<Finding> findings)
    {
        ArgumentNullException.ThrowIfNull(findings);

        if (findings.Any(f => f.Fails))
        {
            return FailExitCode;
        }

        return findings.Any(f => f.Verdict == Verdict.Suspect) ? SuspectExitCode : PassExitCode;
    }

    /// <summary>
    /// Returns BenchmarkDotNet <c>--filter</c> patterns that rerun the suspects and their hand-written references.
    /// </summary>
    /// <param name="findings">The findings of <see cref="Compare"/>.</param>
    /// <returns>One glob per line.</returns>
    public static IReadOnlyList<string> SuspectFilters(IReadOnlyList<Finding> findings)
    {
        ArgumentNullException.ThrowIfNull(findings);

        var filters = new SortedSet<string>(StringComparer.Ordinal);
        foreach (Finding finding in findings.Where(f => f.Verdict == Verdict.Suspect))
        {
            int dot = finding.Key.IndexOf('.', StringComparison.Ordinal);
            string type = finding.Key[..dot];
            string method = finding.Key[(dot + 1)..];
            int underscore = method.LastIndexOf('_');
            string reference = underscore < 0 ? BenchmarkRun.ReferencePrefix : BenchmarkRun.ReferencePrefix + method[underscore..];
            filters.Add("*." + type + "." + method);
            filters.Add("*." + type + "." + reference);
        }

        return [.. filters];
    }

    /// <summary>
    /// Formats <paramref name="findings"/> as a Markdown report for the CI job summary.
    /// </summary>
    /// <param name="baseline">The stored baseline.</param>
    /// <param name="findings">The findings of <see cref="Compare"/>.</param>
    /// <param name="options">The thresholds.</param>
    /// <returns>The Markdown text.</returns>
    public static string FormatMarkdown(Baseline baseline, IReadOnlyList<Finding> findings, GateOptions options)
    {
        ArgumentNullException.ThrowIfNull(baseline);
        ArgumentNullException.ThrowIfNull(findings);
        ArgumentNullException.ThrowIfNull(options);

        var text = new StringBuilder();
        text.AppendLine("### Benchmark regression gate")
            .AppendLine()
            .Append(CultureInfo.InvariantCulture, $"Baseline: {baseline.Environment}. ");

        if (options.TimingReportOnly)
        {
            text.Append(CultureInfo.InvariantCulture, $"Timing is report-only on this machine: slowdowns of more than +{options.Threshold:P0} median time over the hand-written reference ")
                .Append(CultureInfo.InvariantCulture, $"(and at least {options.NoiseFloorNanoseconds} ns) are listed as Slower and don't fail; any new allocation or missing benchmark fails.");
        }
        else
        {
            text.Append(CultureInfo.InvariantCulture, $"Threshold: +{options.Threshold:P0} median time over the hand-written reference ")
                .Append(CultureInfo.InvariantCulture, $"(and at least {options.NoiseFloorNanoseconds} ns), confirmed by {options.RequiredConfirmations} runs; any new allocation fails.");
        }

        text.AppendLine()
            .AppendLine()
            .AppendLine("| Benchmark | Verdict | Baseline ratio | Ratio per run | Baseline alloc | Alloc | Reason |")
            .AppendLine("|---|---|---:|---:|---:|---:|---|");

        foreach (Finding finding in findings)
        {
            string ratios = finding.Ratios.Count == 0
                ? "–"
                : string.Join(", ", finding.Ratios.Select(r => r.ToString("0.000", CultureInfo.InvariantCulture)));
            text.Append(CultureInfo.InvariantCulture, $"| {finding.Key} | {finding.Verdict} | ")
                .Append(double.IsNaN(finding.BaselineRatio) ? "–" : finding.BaselineRatio.ToString("0.000", CultureInfo.InvariantCulture))
                .Append(CultureInfo.InvariantCulture, $" | {ratios} | {Bytes(finding.BaselineAllocatedBytes)} | {Bytes(finding.AllocatedBytes)} | {finding.Reason} |")
                .AppendLine();
        }

        return text.ToString();
    }

    private static Finding Judge(BaselineEntry entry, IReadOnlyList<BenchmarkRun> runs, GateOptions options)
    {
        var ratios = new List<double>();
        int slowRuns = 0;
        int fastRuns = 0;
        long allocated = -1;

        foreach (BenchmarkRun run in runs)
        {
            BenchmarkMeasurement? subject = run.Measurements.FirstOrDefault(m => string.Equals(m.Key, entry.Key, StringComparison.Ordinal));
            BenchmarkMeasurement? reference = subject is null ? null : run.ReferenceFor(subject);
            if (subject is null || reference is null)
            {
                continue;
            }

            double ratio = subject.MedianNanoseconds / reference.MedianNanoseconds;
            double expected = entry.Ratio * reference.MedianNanoseconds;
            double excess = subject.MedianNanoseconds - expected;
            ratios.Add(ratio);
            allocated = Math.Max(allocated, subject.AllocatedBytes);

            if (ratio > entry.Ratio * (1 + options.Threshold) && excess >= options.NoiseFloorNanoseconds)
            {
                slowRuns++;
            }
            else if (ratio < entry.Ratio * (1 - options.Threshold) && -excess >= options.NoiseFloorNanoseconds)
            {
                fastRuns++;
            }
        }

        Finding Make(Verdict verdict, string reason) =>
            new(entry.Key, verdict, entry.Ratio, ratios, entry.AllocatedBytes, allocated, reason);

        if (ratios.Count == 0)
        {
            return Make(Verdict.Missing, "In the baseline but not measured (or its hand-written reference was not); renamed or removed? Update the baseline.");
        }

        if (allocated > entry.AllocatedBytes)
        {
            return Make(Verdict.Regression, string.Create(
                CultureInfo.InvariantCulture, $"Allocates {allocated} B per operation, baseline {entry.AllocatedBytes} B."));
        }

        if (slowRuns == ratios.Count)
        {
            if (options.TimingReportOnly)
            {
                return Make(Verdict.Slower, string.Create(
                    CultureInfo.InvariantCulture, $"Slower than the baseline by more than {options.Threshold:P0} in every run; timing is report-only here."));
            }

            return slowRuns >= options.RequiredConfirmations
                ? Make(Verdict.Regression, string.Create(CultureInfo.InvariantCulture, $"Slower than the baseline by more than {options.Threshold:P0} in all {slowRuns} runs."))
                : Make(Verdict.Suspect, string.Create(CultureInfo.InvariantCulture, $"Slower than the baseline by more than {options.Threshold:P0} in {slowRuns} of {options.RequiredConfirmations} required runs; rerun to confirm."));
        }

        if (slowRuns > 0)
        {
            return Make(Verdict.NotReproduced, string.Create(CultureInfo.InvariantCulture, $"Slower in {slowRuns} of {ratios.Count} runs only; treated as noise."));
        }

        if (allocated < entry.AllocatedBytes || fastRuns == ratios.Count)
        {
            return Make(Verdict.Improved, "Faster or allocating less than the baseline; consider updating it.");
        }

        return Make(Verdict.Pass, "Within the thresholds.");
    }

    private static string Bytes(long bytes) => bytes < 0 ? "–" : bytes.ToString(CultureInfo.InvariantCulture) + " B";
}
