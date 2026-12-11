using System.Xml.Linq;

namespace Iodine.Validation.Policy.Tests;

public class ProjectPolicyTests
{
    private static readonly Dictionary<string, string[]> AllowedSourceReferences = new(StringComparer.Ordinal)
    {
        ["Iodine.Validation"] = ["Iodine.Validation.Generator"],
        ["Iodine.Validation.Generator"] = [],
        ["Iodine.Validation.AspNetCore"] = ["Iodine.Validation"],
        ["Iodine.Validation.Testing"] = ["Iodine.Validation"],
        ["Iodine.Validation.Grpc"] = ["Iodine.Validation"],
        ["Iodine.Validation.Blazor"] = ["Iodine.Validation"],
    };

    [Fact]
    public void Source_projects_reference_only_allowed_projects()
    {
        var violations = new Violations();

        foreach (string project in Repository.Projects("src"))
        {
            string name = Path.GetFileNameWithoutExtension(project);
            string relative = Repository.Relative(project);

            if (!AllowedSourceReferences.TryGetValue(name, out string[]? allowed))
            {
                violations.Add(relative, "new source project. Add it to " + nameof(AllowedSourceReferences) + " with the references it may have (ADR 0012, 0023).");
                continue;
            }

            foreach (XElement reference in ProjectReferences(project))
            {
                string target = Path.GetFileNameWithoutExtension(Include(reference));
                if (!allowed.Contains(target, StringComparer.Ordinal))
                {
                    violations.Add(relative, "references " + target + ", which crosses a package boundary (ADR 0012, 0023).");
                }
            }
        }

        violations.AssertNone("Source project boundaries");
    }

    [Fact]
    public void Runtime_references_the_generator_only_as_an_analyzer()
    {
        string project = Path.Combine(Repository.Root, "src", "Iodine.Validation", "Iodine.Validation.csproj");

        XElement generator = ProjectReferences(project)
            .Single(r => r.Attribute("Include")!.Value.Contains("Iodine.Validation.Generator", StringComparison.Ordinal));

        (generator.Attribute("ReferenceOutputAssembly")?.Value).Should().Be("false");
    }

    [Fact]
    public void Test_and_benchmark_projects_reference_only_source_projects()
    {
        var violations = new Violations();

        foreach (string project in Repository.Projects("tests").Concat(Repository.Projects("benchmarks")))
        {
            foreach (XElement reference in ProjectReferences(project))
            {
                string target = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(project)!, Include(reference)));
                if (!Repository.Relative(target).StartsWith("src/", StringComparison.Ordinal) && !IsGateTestReference(project, target))
                {
                    violations.Add(Repository.Relative(project), "references " + Repository.Relative(target) + "; tests and benchmarks may reference only src projects (ADR 0023).");
                }
            }
        }

        violations.AssertNone("Test and benchmark project boundaries");
    }

    [Fact]
    public void Core_package_has_no_package_dependencies()
    {
        var violations = new Violations();
        string[] files =
        [
            Path.Combine(Repository.Root, "Directory.Build.props"),
            Path.Combine(Repository.Root, "src", "Directory.Build.props"),
            Path.Combine(Repository.Root, "src", "Iodine.Validation", "Iodine.Validation.csproj"),
        ];

        foreach (string file in files)
        {
            foreach (XElement reference in XDocument.Load(file).Descendants("PackageReference"))
            {
                if (!string.Equals(reference.Attribute("PrivateAssets")?.Value, "all", StringComparison.OrdinalIgnoreCase))
                {
                    violations.Add(
                        Repository.Relative(file),
                        "PackageReference " + reference.Attribute("Include")?.Value + " would become a dependency of Iodine.Validation. Mark it PrivateAssets=\"all\" or move it (ADR 0012, 0023).");
                }
            }
        }

        violations.AssertNone("Dependency-free core");
    }

    [Fact]
    public void Tests_use_AwesomeAssertions_and_NSubstitute_only()
    {
        string[] replaced =
        [
            "FluentAssertions", "Shouldly", "NFluent", "Moq", "FakeItEasy", "JustMock", "RhinoMocks", "Telerik.JustMock",
        ];
        var violations = new Violations();

        foreach (string project in Repository.Projects("tests").Concat(Repository.Projects("benchmarks")))
        {
            string[] packages = XDocument.Load(project).Descendants("PackageReference")
                .Select(r => r.Attribute("Include")!.Value)
                .ToArray();

            foreach (string package in packages.Where(p => replaced.Any(r => p.StartsWith(r, StringComparison.OrdinalIgnoreCase))))
            {
                violations.Add(Repository.Relative(project), "references " + package + ". Assert with AwesomeAssertions and mock with NSubstitute (ADR 0026).");
            }

            if (packages.Contains("NSubstitute", StringComparer.Ordinal) && !packages.Contains("NSubstitute.Analyzers.CSharp", StringComparer.Ordinal))
            {
                violations.Add(Repository.Relative(project), "references NSubstitute without NSubstitute.Analyzers.CSharp. Add the analyzer with PrivateAssets=\"all\" (ADR 0026).");
            }
        }

        violations.AssertNone("Test libraries");
    }

    private static bool IsGateTestReference(string project, string target) =>
        Repository.Relative(project) == "tests/Iodine.Validation.Benchmarks.Gate.Tests/Iodine.Validation.Benchmarks.Gate.Tests.csproj"
        && Repository.Relative(target) == "benchmarks/Iodine.Validation.Benchmarks.Gate/Iodine.Validation.Benchmarks.Gate.csproj";

    private static string Include(XElement reference) => reference.Attribute("Include")!.Value.Replace('\\', '/');

    private static IEnumerable<XElement> ProjectReferences(string project) =>
        XDocument.Load(project).Descendants("ProjectReference");
}
