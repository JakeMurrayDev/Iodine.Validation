using System.Text.Json;

namespace Iodine.Validation.Benchmarks.Gate;

/// <summary>
/// The results of one BenchmarkDotNet invocation, read from its JSON reports.
/// </summary>
/// <param name="Environment">A description of the machine and runtime.</param>
/// <param name="Measurements">Every benchmark row.</param>
public sealed record BenchmarkRun(string Environment, IReadOnlyList<BenchmarkMeasurement> Measurements)
{
    /// <summary>
    /// The method-name prefix of the hand-written reference benchmarks every gated benchmark is normalized by.
    /// </summary>
    public const string ReferencePrefix = "HandWritten";

    /// <summary>
    /// Reads every <c>*-report-full*.json</c> file in <paramref name="directory"/> (BenchmarkDotNet's <c>json</c> exporter).
    /// </summary>
    /// <param name="directory">A <c>BenchmarkDotNet.Artifacts/results</c> directory.</param>
    /// <returns>The run.</returns>
    public static BenchmarkRun ReadDirectory(string directory)
    {
        string[] files = Directory.GetFiles(directory, "*-report-full*.json");
        if (files.Length == 0)
        {
            throw new GateException("No BenchmarkDotNet JSON reports (*-report-full*.json) in " + directory + ". Run the benchmarks with --exporters json.");
        }

        Array.Sort(files, StringComparer.Ordinal);
        string environment = string.Empty;
        var measurements = new List<BenchmarkMeasurement>();
        foreach (string file in files)
        {
            BenchmarkRun part = Parse(File.ReadAllText(file));
            environment = part.Environment;
            measurements.AddRange(part.Measurements);
        }

        return new BenchmarkRun(environment, measurements);
    }

    /// <summary>
    /// Parses one BenchmarkDotNet JSON report.
    /// </summary>
    /// <param name="json">The report JSON.</param>
    /// <returns>The run.</returns>
    public static BenchmarkRun Parse(string json)
    {
        using var document = JsonDocument.Parse(json);
        JsonElement root = document.RootElement;
        var measurements = new List<BenchmarkMeasurement>();
        foreach (JsonElement benchmark in root.GetProperty("Benchmarks").EnumerateArray())
        {
            if (!benchmark.TryGetProperty("Statistics", out JsonElement statistics) || statistics.ValueKind != JsonValueKind.Object)
            {
                throw new GateException("Benchmark " + benchmark.GetProperty("FullName").GetString() + " has no statistics; it probably failed.");
            }

            long allocated = benchmark.TryGetProperty("Memory", out JsonElement memory) && memory.ValueKind == JsonValueKind.Object
                ? memory.GetProperty("BytesAllocatedPerOperation").GetInt64()
                : throw new GateException("Benchmark " + benchmark.GetProperty("FullName").GetString() + " has no memory statistics; add [MemoryDiagnoser].");

            measurements.Add(new BenchmarkMeasurement(
                benchmark.GetProperty("Type").GetString()!,
                benchmark.GetProperty("Method").GetString()!,
                statistics.GetProperty("Median").GetDouble(),
                allocated));
        }

        return new BenchmarkRun(Describe(root.GetProperty("HostEnvironmentInfo")), measurements);
    }

    /// <summary>
    /// Returns the benchmarks to gate: methods starting with <paramref name="subjectPrefix"/> in a class that has a
    /// hand-written reference for them.
    /// </summary>
    /// <param name="subjectPrefix">The method-name prefix, such as <c>Iodine</c>.</param>
    /// <returns>The gated measurements.</returns>
    public IEnumerable<BenchmarkMeasurement> Subjects(string subjectPrefix) =>
        Measurements.Where(m => m.Method.StartsWith(subjectPrefix, StringComparison.Ordinal) && ReferenceFor(m) is not null);

    /// <summary>
    /// Finds the hand-written reference for <paramref name="subject"/>: the <c>HandWritten</c> method of the same class,
    /// or <c>HandWritten_X</c> for a method whose name ends in <c>_X</c>.
    /// </summary>
    /// <param name="subject">A benchmark of this run.</param>
    /// <returns>The reference, or <see langword="null"/> when the class has none.</returns>
    public BenchmarkMeasurement? ReferenceFor(BenchmarkMeasurement subject)
    {
        ArgumentNullException.ThrowIfNull(subject);

        int underscore = subject.Method.LastIndexOf('_');
        string reference = underscore < 0 ? ReferencePrefix : ReferencePrefix + subject.Method[underscore..];
        return Measurements.FirstOrDefault(m =>
            string.Equals(m.Type, subject.Type, StringComparison.Ordinal) && string.Equals(m.Method, reference, StringComparison.Ordinal));
    }

    private static string Describe(JsonElement host)
    {
        string Read(string name) => host.TryGetProperty(name, out JsonElement value) ? value.ToString() : "?";

        return Read("ProcessorName") + ", " + Read("OsVersion") + ", " + Read("RuntimeVersion") + " " + Read("Architecture")
            + ", BenchmarkDotNet " + Read("BenchmarkDotNetVersion");
    }
}
