using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Iodine.Validation.Generator.Tests.Emitting;

internal static class EmitterHarness
{
    public const string Format = """
        public static class Fmt
        {
            public static string R(global::Iodine.Validation.ValidationResult result)
            {
                var parts = new global::System.Collections.Generic.List<string>();
                foreach (global::Iodine.Validation.ValidationError e in result.Errors)
                {
                    string severity = e.Severity == global::Iodine.Validation.Severity.Error ? "" : ":" + e.Severity;
                    string value = e.AttemptedValue is null ? "" : "=" + e.AttemptedValue;
                    parts.Add(e.Path + ":" + e.Code + severity + value);
                }

                return (result.IsValid ? "valid" : "invalid") + "[" + string.Join(", ", parts) + "]";
            }
        }
        """;

    private static readonly CSharpParseOptions ParseOptions =
        GeneratorDriverHelper.ParseOptions.WithDocumentationMode(DocumentationMode.Diagnose);

    public static string Emit(ValidatorModel model) =>
        ValidatorEmitter.Emit(model) ?? throw new InvalidOperationException("The emitter returned no source.");

    public static CSharpCompilation Compile(string userSource, IEnumerable<string> generated, IEnumerable<MetadataReference>? extraReferences = null)
    {
        SyntaxTree user = CSharpSyntaxTree.ParseText(userSource, ParseOptions, path: "User.cs");
        SyntaxTree[] trees = [user, .. generated.Select((s, i) => CSharpSyntaxTree.ParseText(s, ParseOptions, path: "Generated" + i + ".g.cs"))];
        return CSharpCompilation.Create(
            "Emitted" + Guid.NewGuid().ToString("N"),
            trees,
            [
                .. ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator).Select(p => MetadataReference.CreateFromFile(p)),
                MetadataReference.CreateFromFile(typeof(Validator<>).Assembly.Location),
                .. extraReferences ?? [],
            ],
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable, warningLevel: 9999));
    }

    public static CSharpCompilation CompileClean(string userSource, params ValidatorModel[] models)
    {
        CSharpCompilation compilation = Compile(userSource, models.Select(Emit));
        AssertClean(compilation);
        return compilation;
    }

    public static void AssertClean(Compilation compilation)
    {
        string[] problems = compilation.GetDiagnostics()
            .Where(d => d.Severity >= DiagnosticSeverity.Warning)
            .Where(d => !(d.Id == "CS1591" && d.Location.SourceTree?.FilePath.EndsWith(".g.cs", StringComparison.Ordinal) == false))
            .Select(d => d.ToString())
            .ToArray();
        (problems.Length == 0).Should().BeTrue(string.Join("\n", problems) + "\n\n" + string.Join("\n\n", compilation.SyntaxTrees.Skip(1).Select(t => t.ToString())));
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    public static string[] Run(Compilation compilation, string method = "Run")
    {
        using var stream = new MemoryStream();
        var result = compilation.Emit(stream);
        result.Success.Should().BeTrue(string.Join("\n", result.Diagnostics));
        stream.Position = 0;

        var context = new AssemblyLoadContext("Emitted", isCollectible: true);
        try
        {
            Assembly assembly = context.LoadFromStream(stream);
            object? output = assembly.GetTypes().Single(t => t.Name == "Probe").GetMethod(method)!.Invoke(null, null);
            return (string[])output!;
        }
        finally
        {
            context.Unload();
        }
    }
}
