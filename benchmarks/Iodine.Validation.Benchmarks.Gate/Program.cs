using System.Globalization;

using Iodine.Validation.Benchmarks.Gate;

try
{
    return Run(args);
}
catch (GateException exception)
{
    await Console.Error.WriteLineAsync("error: " + exception.Message).ConfigureAwait(false);
    return 2;
}

static int Run(string[] args)
{
    if (args.Length == 0 || args[0] is not ("compare" or "update"))
    {
        Console.Error.WriteLine("""
            usage:
              gate compare --baseline <file> --results <dir> [--results <dir> ...]
                           [--threshold 0.10] [--noise-floor-ns 0.5] [--confirmations 2] [--timing gate|report-only]
                           [--summary <markdown file to append to>] [--suspects <filter file to write>]
              gate update  --results <dir> --baseline <file>

            --timing report-only lists slowdowns without failing them; allocations and missing benchmarks still fail.
            Use it where the CPU changes from run to run, such as hosted CI runners (ADR 0041).

            exit codes: 0 pass, 1 regression, 2 bad input, 3 suspects only (rerun them and compare both runs)
            """);
        return 2;
    }

    var options = new GateOptions();
    var results = new List<string>();
    string? baselinePath = null;
    string? summaryPath = null;
    string? suspectsPath = null;

    for (int i = 1; i < args.Length; i++)
    {
        string value = i + 1 < args.Length ? args[i + 1] : throw new GateException("Missing value for " + args[i] + ".");
        switch (args[i])
        {
            case "--baseline": baselinePath = value; break;
            case "--results": results.Add(value); break;
            case "--summary": summaryPath = value; break;
            case "--suspects": suspectsPath = value; break;
            case "--threshold": options = options with { Threshold = double.Parse(value, CultureInfo.InvariantCulture) }; break;
            case "--noise-floor-ns": options = options with { NoiseFloorNanoseconds = double.Parse(value, CultureInfo.InvariantCulture) }; break;
            case "--confirmations": options = options with { RequiredConfirmations = int.Parse(value, CultureInfo.InvariantCulture) }; break;
            case "--timing":
                options = options with
                {
                    TimingReportOnly = value switch
                    {
                        "gate" => false,
                        "report-only" => true,
                        _ => throw new GateException("--timing must be gate or report-only, not " + value + "."),
                    },
                };
                break;
            default: throw new GateException("Unknown option " + args[i] + ".");
        }

        i++;
    }

    if (baselinePath is null || results.Count == 0)
    {
        throw new GateException("Both --baseline and --results are required.");
    }

    if (args[0] == "update")
    {
        Baseline recorded = Baseline.FromRun(BenchmarkRun.ReadDirectory(results[0]), options.SubjectPrefix);
        File.WriteAllText(baselinePath, recorded.Write());
        Console.WriteLine("Wrote " + baselinePath + ": " + recorded);
        return RegressionGate.PassExitCode;
    }

    if (!File.Exists(baselinePath))
    {
        throw new GateException("Baseline " + baselinePath + " not found.");
    }

    Baseline baseline = Baseline.Parse(File.ReadAllText(baselinePath));
    BenchmarkRun[] runs = [.. results.Select(BenchmarkRun.ReadDirectory)];
    IReadOnlyList<Finding> findings = RegressionGate.Compare(baseline, runs, options);
    string report = RegressionGate.FormatMarkdown(baseline, findings, options);
    Console.WriteLine(report);

    if (summaryPath is not null)
    {
        File.AppendAllText(summaryPath, report);
    }

    if (suspectsPath is not null)
    {
        File.WriteAllLines(suspectsPath, RegressionGate.SuspectFilters(findings));
    }

    return RegressionGate.ExitCode(findings);
}
