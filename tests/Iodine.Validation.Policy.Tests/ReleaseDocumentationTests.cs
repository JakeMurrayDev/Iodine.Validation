using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Iodine.Validation.Policy.Tests;

public partial class ReleaseDocumentationTests
{
    private static readonly string[] StateTheVersion =
    [
        "README.md",
        "site/content/guides/introduction.md",
        "site/content/guides/getting-started.md",
        "site/Iodine.Validation.Site/Pages/Home.razor",
    ];

    [Fact]
    public void Documents_that_state_the_version_state_the_current_one()
    {
        string version = CurrentVersion();
        var violations = new Violations();

        foreach (string document in StateTheVersion)
        {
            string text = File.ReadAllText(Path.Combine(Repository.Root, document));
            if (!text.Contains(version, StringComparison.Ordinal))
            {
                violations.Add(document, "does not mention " + version + ", the version in Directory.Build.props. Update it when the version changes.");
            }

            foreach (Match stale in StaleIodineVersion().Matches(text))
            {
                if (stale.Groups["version"].Value != version)
                {
                    violations.Add(document, "states version " + stale.Groups["version"].Value + "; the version in Directory.Build.props is " + version + ".");
                }
            }
        }

        violations.AssertNone("Release documentation");
    }

    [Fact]
    public void Install_commands_match_whether_the_version_is_a_prerelease()
    {
        string version = CurrentVersion();
        bool prerelease = version.Contains('-', StringComparison.Ordinal);
        var violations = new Violations();

        foreach (string document in InstallDocuments())
        {
            string[] lines = File.ReadAllLines(document);
            for (int i = 0; i < lines.Length; i++)
            {
                if (!InstallCommand().IsMatch(lines[i]))
                {
                    continue;
                }

                bool asksForPrerelease = lines[i].Contains("--prerelease", StringComparison.Ordinal)
                    || lines[i].Contains("--version " + version, StringComparison.Ordinal);
                if (prerelease && !asksForPrerelease)
                {
                    violations.Add(Repository.Relative(document) + ":" + (i + 1), "add --prerelease: " + version + " is a prerelease, which dotnet add package skips without it.");
                }
                else if (!prerelease && lines[i].Contains("--prerelease", StringComparison.Ordinal))
                {
                    violations.Add(Repository.Relative(document) + ":" + (i + 1), "drop --prerelease: " + version + " is stable.");
                }
            }
        }

        violations.AssertNone("Install commands");
    }

    private static string CurrentVersion()
    {
        XElement props = XElement.Load(Path.Combine(Repository.Root, "Directory.Build.props"));
        string prefix = props.Descendants("VersionPrefix").Single().Value;
        string suffix = props.Descendants("VersionSuffix").SingleOrDefault()?.Value ?? "";
        return suffix.Length == 0 ? prefix : prefix + "-" + suffix;
    }

    private static IEnumerable<string> InstallDocuments() =>
        Directory.EnumerateFiles(Path.Combine(Repository.Root, "site", "content"), "*.md", SearchOption.AllDirectories)
            .Append(Path.Combine(Repository.Root, "README.md"))
            .Append(Path.Combine(Repository.Root, "site", "Iodine.Validation.Site", "Pages", "Home.razor"));

    [GeneratedRegex(@"dotnet add package Iodine\.Validation")]
    private static partial Regex InstallCommand();

    [GeneratedRegex(@"(?<!BenchmarkDotNet )(?<version>\b\d+\.\d+\.\d+-(?:alpha|beta|preview|rc)(?:\.\d+)?)\b")]
    private static partial Regex StaleIodineVersion();
}
