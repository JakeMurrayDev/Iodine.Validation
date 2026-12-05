using System.Reflection;
using System.Text.RegularExpressions;
using Iodine.Validation.Generator;
using Microsoft.CodeAnalysis;

namespace Iodine.Validation.Policy.Tests;

public class FeatureCoverageTests
{
    [Fact]
    public void Every_diagnostic_has_a_docs_page_and_a_test()
    {
        var violations = new Violations();
        string testSources = ReadAll("tests");

        foreach (string id in DiagnosticIds())
        {
            if (!File.Exists(Path.Combine(Repository.Root, "docs", "diagnostics", id + ".md")))
            {
                violations.Add(id, "has no docs/diagnostics/" + id + ".md (ADR 0016, 0023).");
            }

            if (!testSources.Contains(id, StringComparison.Ordinal))
            {
                violations.Add(id, "is not mentioned by any test (ADR 0023).");
            }
        }

        violations.AssertNone("Diagnostic coverage");
    }

    [Fact]
    public void Every_rule_has_a_test_and_a_benchmark()
    {
        var violations = new Violations();
        string unitTests = ReadAll("tests/Iodine.Validation.Tests");
        string benchmarks = ReadAll("benchmarks");

        foreach (string rule in RuleNames())
        {
            var pattern = new Regex(@"\b" + Regex.Escape(rule) + @"\b", RegexOptions.CultureInvariant);

            if (!pattern.IsMatch(unitTests))
            {
                violations.Add(rule, "has no unit test in tests/Iodine.Validation.Tests (ADR 0017, 0023).");
            }

            if (!pattern.IsMatch(benchmarks))
            {
                violations.Add(rule, "has no benchmark in benchmarks/ (ADR 0019, 0023).");
            }
        }

        violations.AssertNone("Rule coverage");
    }

    private static IEnumerable<string> DiagnosticIds() =>
        typeof(ValidatorGenerator).Assembly
            .GetTypes()
            .SelectMany(t => t.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
            .Where(f => f.FieldType == typeof(DiagnosticDescriptor))
            .Select(f => ((DiagnosticDescriptor)f.GetValue(null)!).Id)
            .Distinct(StringComparer.Ordinal);

    private static IEnumerable<string> RuleNames() =>
        typeof(Validator<>).Assembly
            .GetTypes()
            .SelectMany(t => t.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.DeclaredOnly))
            .Where(m => m.GetCustomAttributes().Any(a => a.GetType().Name == "RuleAttribute"))
            .Select(m => m.Name)
            .Distinct(StringComparer.Ordinal);

    private static string ReadAll(string relativeDirectory) =>
        string.Join(
            "\n",
            Repository.CodeFiles()
                .Where(f => Repository.Relative(f).StartsWith(relativeDirectory + "/", StringComparison.Ordinal))
                .Select(File.ReadAllText));
}
