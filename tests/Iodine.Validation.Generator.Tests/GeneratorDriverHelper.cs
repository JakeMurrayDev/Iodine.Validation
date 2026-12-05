using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Iodine.Validation.Generator.Tests;

internal static class GeneratorDriverHelper
{
    public static readonly CSharpParseOptions ParseOptions = new(LanguageVersion.Preview);

    public static SyntaxTree Parse(string source, CancellationToken cancellationToken = default) =>
        CSharpSyntaxTree.ParseText(source, ParseOptions, cancellationToken: cancellationToken);

    public static CSharpCompilation Compile(string source) =>
        CSharpCompilation.Create(
            "Tests",
            [Parse(source)],
            [
                .. Basic.References(),
                MetadataReference.CreateFromFile(typeof(Validator<>).Assembly.Location),
            ],
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

    public static GeneratorDriver CreateDriver() =>
        CSharpGeneratorDriver.Create(
            [new ValidatorGenerator().AsSourceGenerator()],
            parseOptions: ParseOptions,
            driverOptions: new GeneratorDriverOptions(IncrementalGeneratorOutputKind.None, trackIncrementalGeneratorSteps: true));

    private static class Basic
    {
        public static IEnumerable<MetadataReference> References() =>
            ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
                .Split(Path.PathSeparator)
                .Select(p => MetadataReference.CreateFromFile(p));
    }
}
