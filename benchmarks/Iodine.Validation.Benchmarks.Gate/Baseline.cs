using System.Globalization;
using System.Text.Json;

namespace Iodine.Validation.Benchmarks.Gate;

/// <summary>
/// The stored benchmark baseline: one <see cref="BaselineEntry"/> per gated benchmark.
/// </summary>
/// <param name="Environment">A description of the machine and runtime the baseline was measured on.</param>
/// <param name="Entries">The gated benchmarks, ordered by key.</param>
public sealed record Baseline(string Environment, IReadOnlyList<BaselineEntry> Entries)
{
    /// <summary>
    /// Builds a baseline from a run.
    /// </summary>
    /// <param name="run">The run to record.</param>
    /// <param name="subjectPrefix">The method-name prefix of the gated benchmarks.</param>
    /// <returns>The baseline.</returns>
    public static Baseline FromRun(BenchmarkRun run, string subjectPrefix)
    {
        ArgumentNullException.ThrowIfNull(run);

        var entries = new List<BaselineEntry>();
        foreach (BenchmarkMeasurement subject in run.Subjects(subjectPrefix))
        {
            BenchmarkMeasurement reference = run.ReferenceFor(subject)!;
            entries.Add(new BaselineEntry(subject.Key, subject.MedianNanoseconds, reference.MedianNanoseconds, subject.AllocatedBytes));
        }

        entries.Sort((a, b) => string.CompareOrdinal(a.Key, b.Key));
        return new Baseline(run.Environment, entries);
    }

    /// <summary>
    /// Reads a baseline written by <see cref="Write"/>.
    /// </summary>
    /// <param name="json">The baseline JSON.</param>
    /// <returns>The baseline.</returns>
    public static Baseline Parse(string json)
    {
        using var document = JsonDocument.Parse(json);
        JsonElement root = document.RootElement;
        var entries = new List<BaselineEntry>();
        foreach (JsonElement entry in root.GetProperty("benchmarks").EnumerateArray())
        {
            entries.Add(new BaselineEntry(
                entry.GetProperty("key").GetString()!,
                entry.GetProperty("medianNs").GetDouble(),
                entry.GetProperty("referenceMedianNs").GetDouble(),
                entry.GetProperty("allocatedBytes").GetInt64()));
        }

        return new Baseline(root.GetProperty("environment").GetString() ?? string.Empty, entries);
    }

    /// <summary>
    /// Serializes the baseline as indented JSON with a stable member order, so diffs stay readable.
    /// </summary>
    /// <returns>The JSON text.</returns>
    public string Write()
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
        {
            writer.WriteStartObject();
            writer.WriteString("environment", Environment);
            writer.WriteStartArray("benchmarks");
            foreach (BaselineEntry entry in Entries)
            {
                writer.WriteStartObject();
                writer.WriteString("key", entry.Key);
                writer.WriteNumber("medianNs", Math.Round(entry.MedianNanoseconds, 3));
                writer.WriteNumber("referenceMedianNs", Math.Round(entry.ReferenceMedianNanoseconds, 3));
                writer.WriteNumber("ratio", Math.Round(entry.Ratio, 3));
                writer.WriteNumber("allocatedBytes", entry.AllocatedBytes);
                writer.WriteEndObject();
            }

            writer.WriteEndArray();
            writer.WriteEndObject();
        }

        return System.Text.Encoding.UTF8.GetString(stream.ToArray()) + "\n";
    }

    /// <summary>
    /// Finds the entry with the given key.
    /// </summary>
    /// <param name="key">The <c>Type.Method</c> key.</param>
    /// <returns>The entry, or <see langword="null"/> when the benchmark is not in the baseline.</returns>
    public BaselineEntry? Find(string key) => Entries.FirstOrDefault(e => string.Equals(e.Key, key, StringComparison.Ordinal));

    /// <inheritdoc/>
    public override string ToString() =>
        string.Create(CultureInfo.InvariantCulture, $"{Entries.Count} gated benchmarks measured on {Environment}");
}
