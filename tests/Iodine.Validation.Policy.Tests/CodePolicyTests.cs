using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Iodine.Validation.Policy.Tests;

public class CodePolicyTests
{
    private static readonly string[] SuppressionAttributes =
        ["SuppressMessage", "SuppressMessageAttribute", "UnconditionalSuppressMessage", "UnconditionalSuppressMessageAttribute"];

    [Fact]
    public void Code_has_no_comments()
    {
        var violations = new Violations();

        foreach ((string path, SyntaxNode root) in ParseCodeFiles())
        {
            foreach (SyntaxTrivia trivia in root.DescendantTrivia(descendIntoTrivia: true))
            {
                if (trivia.IsKind(SyntaxKind.SingleLineCommentTrivia) || trivia.IsKind(SyntaxKind.MultiLineCommentTrivia))
                {
                    violations.Add(
                        Location(path, trivia.GetLocation()),
                        "comment found. Express the intent with names, types or a test; if it describes a rule, make it a check (ADR 0023).");
                }
            }
        }

        violations.AssertNone("No comments in C# code");
    }

    [Fact]
    public void Code_has_no_warning_suppressions()
    {
        var violations = new Violations();

        foreach ((string path, SyntaxNode root) in ParseCodeFiles())
        {
            string relative = Repository.Relative(path);

            foreach (PragmaWarningDirectiveTriviaSyntax pragma in root
                         .DescendantTrivia(descendIntoTrivia: true)
                         .Select(t => t.GetStructure())
                         .OfType<PragmaWarningDirectiveTriviaSyntax>()
                         .Where(p => p.DisableOrRestoreKeyword.IsKind(SyntaxKind.DisableKeyword)))
            {
                foreach (string id in pragma.ErrorCodes.Select(c => c.ToString()).DefaultIfEmpty("*"))
                {
                    if (!SuppressionAllowList.Allows(relative, id))
                    {
                        violations.Add(Location(path, pragma.GetLocation()), "#pragma warning disable " + id + ". Fix the cause instead (ADR 0023).");
                    }
                }
            }

            foreach (AttributeSyntax attribute in root.DescendantNodes().OfType<AttributeSyntax>())
            {
                string name = attribute.Name.ToString().Split('.')[^1];
                if (SuppressionAttributes.Contains(name, StringComparer.Ordinal))
                {
                    string id = attribute.ArgumentList?.Arguments.Count > 1 ? attribute.ArgumentList.Arguments[1].ToString().Trim('"') : "*";
                    if (!SuppressionAllowList.Allows(relative, id))
                    {
                        violations.Add(Location(path, attribute.GetLocation()), "[" + name + "] suppresses " + id + ". Fix the cause instead (ADR 0023).");
                    }
                }
            }
        }

        violations.AssertNone("No warning suppressions in C# code");
    }

    [Fact]
    public void Build_files_and_editorconfig_have_no_suppressions()
    {
        var violations = new Violations();

        foreach (string path in Repository.BuildFiles())
        {
            string relative = Repository.Relative(path);
            string[] lines = File.ReadAllLines(path);
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].Contains("<NoWarn", StringComparison.Ordinal) && !SuppressionAllowList.Allows(relative, "NoWarn"))
                {
                    violations.Add(relative + ":" + (i + 1), "<NoWarn> found. Fix the cause instead (ADR 0023).");
                }
            }
        }

        foreach (string path in Directory.EnumerateFiles(Repository.Root, ".editorconfig", SearchOption.AllDirectories))
        {
            string relative = Repository.Relative(path);
            string[] lines = File.ReadAllLines(path);
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Replace(" ", "", StringComparison.Ordinal);
                if (line.StartsWith("dotnet_diagnostic.", StringComparison.Ordinal)
                    && (line.EndsWith("=none", StringComparison.Ordinal)
                        || line.EndsWith("=silent", StringComparison.Ordinal)
                        || line.EndsWith("=suggestion", StringComparison.Ordinal))
                    && !SuppressionAllowList.Allows(relative, line.Split('.')[1]))
                {
                    violations.Add(relative + ":" + (i + 1), "diagnostic severity downgraded. Fix the cause instead (ADR 0023).");
                }
            }
        }

        violations.AssertNone("No suppressions in build files or .editorconfig");
    }

    [Fact]
    public void Runtime_has_no_string_interpolation()
    {
        var violations = new Violations();

        foreach ((string path, SyntaxNode root) in ParseCodeFiles())
        {
            if (!Repository.Relative(path).StartsWith("src/Iodine.Validation/", StringComparison.Ordinal))
            {
                continue;
            }

            foreach (InterpolatedStringExpressionSyntax interpolation in root.DescendantNodes().OfType<InterpolatedStringExpressionSyntax>())
            {
                violations.Add(
                    Location(path, interpolation.GetLocation()),
                    "string interpolation hides allocations. Build strings explicitly, on the failure path only (ADR 0007, 0023).");
            }
        }

        violations.AssertNone("No string interpolation in the runtime");
    }

    private static IEnumerable<(string Path, SyntaxNode Root)> ParseCodeFiles() =>
        Repository.CodeFiles().Select(path => (path, CSharpSyntaxTree
            .ParseText(File.ReadAllText(path), new CSharpParseOptions(LanguageVersion.Preview), path)
            .GetRoot()));

    private static string Location(string path, Location location) =>
        Repository.Relative(path) + ":" + (location.GetLineSpan().StartLinePosition.Line + 1);
}
