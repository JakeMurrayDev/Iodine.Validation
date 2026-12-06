using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Iodine.Validation.Generator.Tests.Analyzers;

public class EndpointValidationAnalyzerTests
{
    private const string Endpoints = """
        namespace Microsoft.AspNetCore.Builder
        {
            public sealed class RouteHandlerBuilder
            {
            }

            public static class IodineEndpointConventionBuilderExtensions
            {
                public static RouteHandlerBuilder Validate<T>(this RouteHandlerBuilder builder) => builder;
            }
        }
        """;

    private const string Models = """
        using Iodine.Validation;
        using Microsoft.AspNetCore.Builder;

        namespace Sample;

        public sealed record Order(string Sku);

        public sealed record Unvalidated(string Name);

        public sealed record Handwritten(string Name);

        public sealed record Box<T>(T Value);

        [Validator]
        public sealed partial class OrderValidator : Validator<Order>
        {
            static void Rules(RuleSet<Order> r) => r.RuleFor(x => x.Sku).NotEmpty();
        }

        [Validator]
        public sealed partial class BoxValidator : Validator<Box<int>>
        {
            static void Rules(RuleSet<Box<int>> r) => r.RuleFor(x => x.Value).GreaterThan(0);
        }

        public sealed class HandwrittenValidator : IValidator<Handwritten>
        {
            public ValidationResult Validate(in Handwritten value) => default;

            public bool IsValid(in Handwritten value) => true;

            public bool TryValidate(in Handwritten value, out Validated<Handwritten> validated, out ValidationResult result)
            {
                validated = default;
                result = default;
                return false;
            }
        }
        """;

    [Theory]
    [InlineData("Order")]
    [InlineData("Handwritten")]
    [InlineData("Box<int>")]
    public async Task Types_with_a_validator_are_not_reported(string type)
    {
        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync("builder.Validate<" + type + ">();");

        diagnostics.Should().BeEmpty();
    }

    [Fact]
    public async Task IODINE0180_reports_a_type_without_a_validator()
    {
        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync("builder.Validate<Unvalidated>();");

        diagnostics.Should().ContainSingle().Which.Id.Should().Be("IODINE0180");
        diagnostics[0].GetMessage(System.Globalization.CultureInfo.InvariantCulture).Should().Contain("Validate<Unvalidated>()");
        diagnostics[0].Severity.Should().Be(DiagnosticSeverity.Warning);
    }

    [Fact]
    public async Task Type_parameters_are_not_reported()
    {
        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync("Generic<Unvalidated>(builder);", "static void Generic<T>(RouteHandlerBuilder b) => b.Validate<T>();");

        diagnostics.Should().BeEmpty();
    }

    [Fact]
    public async Task Validators_in_referenced_assemblies_count()
    {
        CSharpCompilation library = CSharpCompilation.Create(
            "Library",
            [GeneratorDriverHelper.Parse(Models.Replace("namespace Sample;", "namespace Library;", StringComparison.Ordinal), TestContext.Current.CancellationToken)],
            GeneratorDriverHelper.Compile(string.Empty).References,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        library = library.AddSyntaxTrees(GeneratorDriverHelper.Parse(Endpoints, TestContext.Current.CancellationToken));

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(
            "builder.Validate<Library.Handwritten>(); builder.Validate<Library.Order>();",
            references: [library.ToMetadataReference()],
            includeEndpoints: false);

        diagnostics.Should().BeEmpty();
    }

    [Fact]
    public async Task Nothing_is_reported_without_the_AspNetCore_package()
    {
        CSharpCompilation compilation = GeneratorDriverHelper.Compile(Models.Replace("using Microsoft.AspNetCore.Builder;", string.Empty, StringComparison.Ordinal));

        ImmutableArray<Diagnostic> diagnostics = await RunAnalyzerAsync(compilation);

        diagnostics.Should().BeEmpty();
    }

    private static async Task<ImmutableArray<Diagnostic>> AnalyzeAsync(
        string statements,
        string members = "",
        MetadataReference[]? references = null,
        bool includeEndpoints = true)
    {
        string program = """
            using Microsoft.AspNetCore.Builder;
            using Sample;

            namespace Sample;

            public static class Program
            {
                public static void Map(RouteHandlerBuilder builder)
                {
                    STATEMENTS
                }

                MEMBERS
            }
            """.Replace("STATEMENTS", statements, StringComparison.Ordinal).Replace("MEMBERS", members, StringComparison.Ordinal);

        CSharpCompilation compilation = GeneratorDriverHelper.Compile(Models)
            .AddSyntaxTrees(GeneratorDriverHelper.Parse(program, TestContext.Current.CancellationToken))
            .AddReferences(references ?? []);
        if (includeEndpoints)
        {
            compilation = compilation.AddSyntaxTrees(GeneratorDriverHelper.Parse(Endpoints, TestContext.Current.CancellationToken));
        }

        GeneratorDriverHelper.CreateDriver().RunGeneratorsAndUpdateCompilation(compilation, out Compilation generated, out _, TestContext.Current.CancellationToken);
        generated.GetDiagnostics(TestContext.Current.CancellationToken).Where(d => d.Severity == DiagnosticSeverity.Error).Should().BeEmpty();

        return await RunAnalyzerAsync(generated);
    }

    private static Task<ImmutableArray<Diagnostic>> RunAnalyzerAsync(Compilation compilation) =>
        new CompilationWithAnalyzers(compilation, [new EndpointValidationAnalyzer()], new CompilationWithAnalyzersOptions(new AnalyzerOptions([]), null, concurrentAnalysis: true, logAnalyzerExecutionTime: false))
            .GetAnalyzerDiagnosticsAsync(TestContext.Current.CancellationToken);
}
