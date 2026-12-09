using System.Runtime.CompilerServices;
using System.Text;
using Microsoft.CodeAnalysis;

namespace Iodine.Validation.Generator.Tests;

/// <summary>
/// Minimal snapshot testing for generated code (ADR 0019).
/// <para>
/// Snapshots live in <c>Snapshots/{TestClass}.{TestMethod}.verified.cs</c> next to the test file and are committed.
/// On mismatch (or a missing snapshot) the actual output is written to <c>.received.cs</c> and the test fails.
/// To accept changes, run the tests with <c>IODINE_ACCEPT_SNAPSHOTS=1</c>, then review the diff in git.
/// </para>
/// </summary>
internal static class Snapshot
{
    private const string AcceptVariable = "IODINE_ACCEPT_SNAPSHOTS";
    private const string DeterministicPrefix = "/_/";

    private static readonly Lazy<string> RepoRoot = new(FindRepoRoot);

    /// <summary>Renders every generated source and diagnostic from a generator run, then matches it against the snapshot.</summary>
    public static void Match(
        GeneratorDriver driver,
        [CallerFilePath] string testFile = "",
        [CallerMemberName] string testName = "")
    {
        GeneratorDriverRunResult run = driver.GetRunResult();
        var sb = new StringBuilder();

        foreach (Diagnostic diagnostic in run.Diagnostics.OrderBy(d => d.Id, StringComparer.Ordinal))
        {
            sb.Append("// diagnostic: ").AppendLine(diagnostic.ToString());
        }

        foreach (GeneratedSourceResult source in run.Results
                     .SelectMany(r => r.GeneratedSources)
                     .OrderBy(s => s.HintName, StringComparer.Ordinal))
        {
            sb.Append("//------ ").Append(source.HintName).AppendLine(" ------");
            sb.AppendLine(source.SourceText.ToString().TrimEnd());
            sb.AppendLine();
        }

        Match(sb.ToString(), testFile, testName);
    }

    /// <summary>Matches arbitrary text against the snapshot for the calling test.</summary>
    public static void Match(string actual, string testFile, string testName)
    {
        string resolvedTestFile = ResolveCallerPath(testFile);
        string directory = Path.Combine(Path.GetDirectoryName(resolvedTestFile)!, "Snapshots");
        string stem = Path.Combine(directory, $"{Path.GetFileNameWithoutExtension(resolvedTestFile)}.{testName}");
        string verifiedPath = stem + ".verified.cs";
        string receivedPath = stem + ".received.cs";

        string normalized = Normalize(actual);
        bool accept = Environment.GetEnvironmentVariable(AcceptVariable) == "1";

        if (File.Exists(verifiedPath) && Normalize(File.ReadAllText(verifiedPath)) == normalized)
        {
            File.Delete(receivedPath);
            return;
        }

        Directory.CreateDirectory(directory);

        if (accept)
        {
            File.WriteAllText(verifiedPath, normalized);
            File.Delete(receivedPath);
            return;
        }

        File.WriteAllText(receivedPath, normalized);
        throw new Xunit.Sdk.XunitException(
            File.Exists(verifiedPath)
                ? $"Snapshot mismatch. Compare:\n  {verifiedPath}\n  {receivedPath}\nRe-run with {AcceptVariable}=1 to accept."
                : $"No snapshot yet. Review {receivedPath}, then re-run with {AcceptVariable}=1 to accept.");
    }

    internal static string ResolveCallerPath(string callerFilePath)
    {
        string normalized = callerFilePath.Replace('\\', '/');
        if (normalized.StartsWith(DeterministicPrefix, StringComparison.Ordinal))
        {
            string relative = normalized[DeterministicPrefix.Length..].Replace('/', Path.DirectorySeparatorChar);
            return Path.Combine(RepoRoot.Value, relative);
        }

        return callerFilePath;
    }

    private static string FindRepoRoot()
    {
        for (DirectoryInfo? dir = new(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "Iodine.Validation.slnx")))
            {
                return dir.FullName;
            }
        }

        throw new InvalidOperationException("Could not find Iodine.Validation.slnx above " + AppContext.BaseDirectory);
    }

    private static string Normalize(string text) => text.Replace("\r\n", "\n", StringComparison.Ordinal).TrimEnd() + "\n";
}
