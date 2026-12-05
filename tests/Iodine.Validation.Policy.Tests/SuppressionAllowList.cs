namespace Iodine.Validation.Policy.Tests;

/// <summary>
/// Reads <c>eng/policy/allowed-suppressions.txt</c>, the reviewed list of permitted warning suppressions.
/// </summary>
/// <remarks>
/// Each non-blank line is <c>relative/path|DIAGNOSTICID</c>.
/// </remarks>
internal static class SuppressionAllowList
{
    private static readonly HashSet<string> Entries = File
        .ReadAllLines(Path.Combine(Repository.Root, "eng", "policy", "allowed-suppressions.txt"))
        .Select(l => l.Trim())
        .Where(l => l.Length > 0)
        .ToHashSet(StringComparer.Ordinal);

    /// <summary>
    /// Returns a value indicating whether suppressing <paramref name="id"/> in <paramref name="relativePath"/> is allowed.
    /// </summary>
    /// <param name="relativePath">The repository-relative file path.</param>
    /// <param name="id">The diagnostic id being suppressed.</param>
    /// <returns><see langword="true"/> if the suppression is on the allow-list; otherwise, <see langword="false"/>.</returns>
    public static bool Allows(string relativePath, string id) => Entries.Contains(relativePath + "|" + id);
}
