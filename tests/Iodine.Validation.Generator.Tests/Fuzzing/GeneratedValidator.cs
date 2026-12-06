using System.Reflection;
using System.Runtime.Loader;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Iodine.Validation.Generator.Tests.Fuzzing;

internal sealed class GeneratedValidator : IDisposable
{
    private static readonly CSharpParseOptions ParseOptions =
        GeneratorDriverHelper.ParseOptions.WithDocumentationMode(DocumentationMode.Diagnose);

    private static readonly MetadataReference[] References =
    [
        .. ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator).Select(static p => MetadataReference.CreateFromFile(p)),
        MetadataReference.CreateFromFile(typeof(Validator<>).Assembly.Location),
        MetadataReference.CreateFromFile(typeof(FuzzModel).Assembly.Location),
    ];

    private readonly AssemblyLoadContext _context;
    private readonly Assembly _assembly;
    private readonly Func<FuzzModel, int, ValidationResult>? _validate;
    private readonly Func<FuzzModel, bool>? _isValid;

    private GeneratedValidator(AssemblyLoadContext context, Assembly assembly, bool probe)
    {
        _context = context;
        _assembly = assembly;
        if (probe)
        {
            Type type = assembly.GetType("FuzzOut.Probe", throwOnError: true)!;
            _validate = type.GetMethod("Validate")!.CreateDelegate<Func<FuzzModel, int, ValidationResult>>();
            _isValid = type.GetMethod("IsValid")!.CreateDelegate<Func<FuzzModel, bool>>();
        }
    }

    public static string Source(ValidatorSpec spec)
    {
        var sb = new StringBuilder();
        sb.AppendLine("using System.Linq;");
        sb.AppendLine("using Iodine.Validation;");
        sb.AppendLine("using Iodine.Validation.Generator.Tests.Fuzzing;");
        sb.AppendLine();
        sb.AppendLine("namespace FuzzOut;");
        sb.AppendLine();
        foreach (ValidatorSpec child in ChildValidators.All)
        {
            sb.AppendLine(child.Render());
        }

        sb.AppendLine(spec.Render());
        sb.Append("public static class Probe").AppendLine();
        sb.AppendLine("{");
        if (spec.IsAsync)
        {
            sb.Append("    public static ValidationResult Validate(FuzzModel value, int sets) => ").Append(spec.ClassName).Append(".Instance.ValidateAsync(value, (").Append(spec.ClassName).AppendLine(".Sets)sets).AsTask().GetAwaiter().GetResult();");
            sb.AppendLine();
            sb.Append("    public static bool IsValid(FuzzModel value) => ").Append(spec.ClassName).AppendLine(".Instance.IsValidAsync(value).AsTask().GetAwaiter().GetResult();");
        }
        else
        {
            sb.Append("    public static ValidationResult Validate(FuzzModel value, int sets) => ").Append(spec.ClassName).Append(".Instance.Validate(value, (").Append(spec.ClassName).AppendLine(".Sets)sets);");
            sb.AppendLine();
            sb.Append("    public static bool IsValid(FuzzModel value) => ").Append(spec.ClassName).AppendLine(".Instance.IsValid(value);");
        }
        sb.AppendLine("}");
        return sb.ToString();
    }

    public static GeneratedValidator Load(string source) => Load(source, probe: true);

    private static GeneratedValidator Load(string source, bool probe)
    {
        Compilation output = CompileClean(source);
        using var stream = new MemoryStream();
        Microsoft.CodeAnalysis.Emit.EmitResult emitted = output.Emit(stream);
        emitted.Success.Should().BeTrue(string.Join("\n", emitted.Diagnostics));
        stream.Position = 0;

        var context = new AssemblyLoadContext("Fuzz", isCollectible: true);
        try
        {
            return new GeneratedValidator(context, context.LoadFromStream(stream), probe);
        }
        catch
        {
            context.Unload();
            throw;
        }
    }

    public static ValidationResult ValidateOnce(string source, string validator, object model)
    {
        using GeneratedValidator loaded = Load(source, probe: false);
        Type type = loaded._assembly.GetType("FuzzOut." + validator, throwOnError: true)!;
        object instance = type.GetProperty("Instance")!.GetValue(null)!;
        MethodInfo validate = type.GetMethod("Validate")!;
        object sets = Enum.ToObject(validate.GetParameters()[1].ParameterType, 1);
        return (ValidationResult)validate.Invoke(instance, [model, sets])!;
    }

    public static string[] Scenario(string source, string scenario)
    {
        using GeneratedValidator loaded = Load(source, probe: false);
        Type type = loaded._assembly.GetType("FuzzOut.Scenarios", throwOnError: true)!;
        var pending = (Task<ValidationResult>)type.GetMethod(scenario)!.Invoke(null, null)!;
        return [.. pending.GetAwaiter().GetResult().Errors.ToArray().Select(static e => e.Path + ":" + e.Code)];
    }

    public static Compilation CompileClean(string source)
    {
        CSharpCompilation input = CSharpCompilation.Create(
            "Fuzz" + Guid.NewGuid().ToString("N"),
            [CSharpSyntaxTree.ParseText(source, ParseOptions, path: "User.cs")],
            References,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable, warningLevel: 9999));

        GeneratorDriver driver = CSharpGeneratorDriver
            .Create([new ValidatorGenerator().AsSourceGenerator()], parseOptions: ParseOptions)
            .RunGeneratorsAndUpdateCompilation(input, out Compilation output, out _);

        GeneratorRunResult run = driver.GetRunResult().Results.Single();
        run.Exception.Should().BeNull();
        string[] problems =
        [
            .. run.Diagnostics.Select(static d => "generator: " + d),
            .. output.GetDiagnostics()
                .Where(static d => d.Severity >= DiagnosticSeverity.Warning)
                .Where(static d => !(d.Id == "CS1591" && d.Location.SourceTree?.FilePath == "User.cs"))
                .Select(static d => d.ToString()),
        ];
        if (problems.Length != 0)
        {
            throw new Xunit.Sdk.XunitException(string.Join("\n", problems) + "\n\n" + string.Join("\n\n", output.SyntaxTrees.Skip(1).Select(static t => t.ToString())));
        }

        return output;
    }

    public ValidationResult Validate(FuzzModel model, int sets) => _validate!(model, sets);

    public bool IsValid(FuzzModel model) => _isValid!(model);

    public void Dispose() => _context.Unload();
}
