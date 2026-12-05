namespace Iodine.Validation.Policy.Tests;

/// <summary>
/// Locates files in the repository under test.
/// </summary>
internal static class Repository
{
    private static readonly string[] CodeRoots = ["src", "tests", "benchmarks"];

    /// <summary>
    /// Gets the absolute path of the repository root.
    /// </summary>
    public static string Root { get; } = FindRoot();

    /// <summary>
    /// Returns the repository-relative path of <paramref name="path"/>, using forward slashes.
    /// </summary>
    /// <param name="path">An absolute path inside the repository.</param>
    /// <returns>The relative path.</returns>
    public static string Relative(string path) => Path.GetRelativePath(Root, path).Replace('\\', '/');

    /// <summary>
    /// Returns every hand-written C# file under <c>src</c>, <c>tests</c> and <c>benchmarks</c>.
    /// </summary>
    /// <returns>Absolute file paths.</returns>
    public static IEnumerable<string> CodeFiles() =>
        CodeRoots
            .Select(r => Path.Combine(Root, r))
            .Where(Directory.Exists)
            .SelectMany(d => Directory.EnumerateFiles(d, "*.cs", SearchOption.AllDirectories))
            .Where(f => !IsBuildOutput(f) && !Relative(f).Contains("/Snapshots/", StringComparison.Ordinal));

    /// <summary>
    /// Returns every MSBuild project and props/targets file in the repository.
    /// </summary>
    /// <returns>Absolute file paths.</returns>
    public static IEnumerable<string> BuildFiles() =>
        Directory.EnumerateFiles(Root, "*.*", SearchOption.AllDirectories)
            .Where(f => f.EndsWith(".csproj", StringComparison.Ordinal)
                || f.EndsWith(".props", StringComparison.Ordinal)
                || f.EndsWith(".targets", StringComparison.Ordinal))
            .Where(f => !IsBuildOutput(f) && !Relative(f).StartsWith(".git/", StringComparison.Ordinal));

    /// <summary>
    /// Returns every <c>*.csproj</c> under <paramref name="relativeDirectory"/>.
    /// </summary>
    /// <param name="relativeDirectory">A repository-relative directory such as <c>src</c>.</param>
    /// <returns>Absolute file paths.</returns>
    public static IEnumerable<string> Projects(string relativeDirectory) =>
        Directory.EnumerateFiles(Path.Combine(Root, relativeDirectory), "*.csproj", SearchOption.AllDirectories)
            .Where(f => !IsBuildOutput(f));

    private static bool IsBuildOutput(string path)
    {
        string relative = Relative(path);
        return relative.Contains("/bin/", StringComparison.Ordinal) || relative.Contains("/obj/", StringComparison.Ordinal);
    }

    private static string FindRoot()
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
}
