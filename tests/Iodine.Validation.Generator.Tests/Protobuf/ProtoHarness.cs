using System.Collections.Immutable;
using System.Runtime.CompilerServices;
using Iodine.Validation.Generator.Tests.Parsing;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Iodine.Validation.Generator.Tests.Protobuf;

/// <summary>
/// Compiles validators together with the C# that protoc generates for <c>tests/Protos</c>, as a project that uses Grpc.Tools does.
/// </summary>
internal static class ProtoHarness
{
    public const string Usings = """
        using System;
        using Iodine.Validation;
        using Iodine.Validation.Tests.Protos;
        using Iodine.Validation.Tests.Protos.Legacy;

        namespace Sample;

        """;

    public static readonly MetadataReference Protobuf = MetadataReference.CreateFromFile(typeof(Google.Protobuf.IMessage).Assembly.Location);

    public static ImmutableArray<SyntaxTree> ProtoSources() =>
    [
        .. Directory.GetFiles(ProtoDirectory(), "*.cs")
            .Order(StringComparer.Ordinal)
            .Select(path => CSharpSyntaxTree.ParseText(File.ReadAllText(path), GeneratorDriverHelper.ParseOptions, path)),
    ];

    public static MetadataReference ProtoLibrary()
    {
        CSharpCompilation library = CSharpCompilation.Create(
            "Protos",
            ProtoSources(),
            [.. References(), Protobuf],
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        return library.ToMetadataReference();
    }

    public static ParserHarness.Result Run(string source, bool protosAsSource = true)
    {
        CSharpCompilation compilation = ParserHarness.Compile(Usings + source, protosAsSource ? Protobuf : ProtoLibrary(), Protobuf);
        if (protosAsSource)
        {
            compilation = compilation.AddSyntaxTrees(ProtoSources());
        }

        GeneratorDriver driver = GeneratorDriverHelper.CreateDriver().RunGenerators(compilation, TestContext.Current.CancellationToken);
        GeneratorRunResult run = driver.GetRunResult().Results.Single();
        run.Exception.Should().BeNull();
        ImmutableArray<ValidatorModel> models =
        [
            .. run.TrackedSteps[TrackingNames.Validators]
                .SelectMany(step => step.Outputs)
                .Select(output => (ValidatorModel)output.Value),
        ];
        return new ParserHarness.Result(Usings + source, models, run.Diagnostics);
    }

    public static (GeneratorDriver Driver, Compilation Output) Generate(string source)
    {
        CSharpCompilation compilation = ParserHarness.Compile(Usings + source, Protobuf).AddSyntaxTrees(ProtoSources());
        GeneratorDriver driver = GeneratorDriverHelper.CreateDriver()
            .RunGeneratorsAndUpdateCompilation(compilation, out Compilation output, out _, TestContext.Current.CancellationToken);
        return (driver, output);
    }

    private static IEnumerable<MetadataReference> References() =>
        ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Select(p => MetadataReference.CreateFromFile(p));

    private static string ProtoDirectory([CallerFilePath] string file = "") =>
        Path.Combine(Path.GetDirectoryName(Snapshot.ResolveCallerPath(file))!, "..", "obj", "protos");
}
