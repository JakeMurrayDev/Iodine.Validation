using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Iodine.Validation.Generator.Tests.Parsing;

internal static class ParserHarness
{
    public const string FilePath = "/src/Validators.cs";

    public const string TestRules = """
        namespace TestRules
        {
            using System;
            using System.Collections.Generic;
            using Iodine.Validation;

            public static class Checks
            {
                [Rule(Message = "{DisplayName} must not be empty.")]
                public static bool Present(string? value) => !string.IsNullOrEmpty(value);

                [Rule(Code = "MaxLen", Message = "{DisplayName} must be at most {MaxLength} characters.")]
                public static bool MaxChars(string? value, int maxLength) => value is null || value.Length <= maxLength;

                [Rule]
                public static bool Exceeds<T>(T value, T other) where T : IComparable<T> => value.CompareTo(other) > 0;

                [Rule]
                public static bool OneOf<T>(T value, params T[] values) => Array.IndexOf(values, value) >= 0;

                [Rule]
                public static bool Fits(string? value, System.Text.RegularExpressions.Regex regex) => value is null || regex.IsMatch(value);

                [Rule]
                public static bool AtLeastCount<T>(IEnumerable<T>? value, int min) => value is null || System.Linq.Enumerable.Count(value) >= min;
            }

            public static class CheckStubs
            {
                [RuleStub(typeof(Checks), "Present")]
                public static IRuleBuilder<T, string?> Present<T>(this IRuleBuilder<T, string?> builder) => builder;

                [RuleStub(typeof(Checks), "MaxChars")]
                public static IRuleBuilder<T, string?> MaxChars<T>(this IRuleBuilder<T, string?> builder, int maxLength) => builder;

                [RuleStub(typeof(Checks), "Exceeds")]
                public static IRuleBuilder<T, TProperty> Exceeds<T, TProperty>(this IRuleBuilder<T, TProperty> builder, TProperty other) where TProperty : IComparable<TProperty> => builder;

                [RuleStub(typeof(Checks), "Exceeds")]
                public static IRuleBuilder<T, TProperty> Exceeds<T, TProperty>(this IRuleBuilder<T, TProperty> builder, Func<T, TProperty> other) where TProperty : IComparable<TProperty> => builder;

                [RuleStub(typeof(Checks), "OneOf")]
                public static IRuleBuilder<T, TProperty> OneOf<T, TProperty>(this IRuleBuilder<T, TProperty> builder, params TProperty[] values) => builder;

                [RuleStub(typeof(Checks), "Fits")]
                public static IRuleBuilder<T, string?> Fits<T>(this IRuleBuilder<T, string?> builder, System.Text.RegularExpressions.Regex regex) => builder;

                [RuleStub(typeof(Checks), "AtLeastCount")]
                public static IRuleBuilder<T, IEnumerable<TElement>?> AtLeastCount<T, TElement>(this IRuleBuilder<T, IEnumerable<TElement>?> builder, int min) => builder;
            }
        }

        namespace Iodine.Validation.TestCatalog
        {
            using System;
            using Iodine.Validation;

            public static class EnumChecks
            {
                [Rule(Message = "{DisplayName} has a range of values which does not include {PropertyValue}.")]
                public static bool IsInEnum<TEnum>(TEnum value) where TEnum : struct, Enum => Enum.IsDefined(value);
            }

            public static class EnumStubs
            {
                [RuleStub(typeof(EnumChecks), "IsInEnum")]
                public static IRuleBuilder<T, TEnum> IsInEnum<T, TEnum>(this IRuleBuilder<T, TEnum> builder) => builder;
            }
        }
        """;

    private static readonly ImmutableArray<MetadataReference> References =
    [
        .. ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Select(p => MetadataReference.CreateFromFile(p)),
        MetadataReference.CreateFromFile(typeof(Validator<>).Assembly.Location),
    ];

    public static CSharpCompilation Compile(string source, params MetadataReference[] extraReferences) =>
        CSharpCompilation.Create(
            "Tests",
            [
                CSharpSyntaxTree.ParseText(source, GeneratorDriverHelper.ParseOptions, FilePath),
                CSharpSyntaxTree.ParseText(TestRules, GeneratorDriverHelper.ParseOptions, "/src/TestRules.cs"),
            ],
            [.. References, .. extraReferences],
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));

    public static CSharpCompilation CompileLibrary(string name, string source) =>
        CSharpCompilation.Create(
            name,
            [CSharpSyntaxTree.ParseText(source, GeneratorDriverHelper.ParseOptions, "/lib/" + name + ".cs")],
            References,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));

    public static Result Run(string source, params MetadataReference[] extraReferences)
    {
        CSharpCompilation compilation = Compile(source, extraReferences);
        GeneratorDriver driver = GeneratorDriverHelper.CreateDriver().RunGenerators(compilation, TestContext.Current.CancellationToken);
        GeneratorRunResult run = driver.GetRunResult().Results.Single();
        run.Exception.Should().BeNull();

        ImmutableArray<ValidatorModel> models =
        [
            .. run.TrackedSteps[TrackingNames.Validators]
                .SelectMany(step => step.Outputs)
                .Select(output => (ValidatorModel)output.Value),
        ];

        return new Result(source, models, run.Diagnostics);
    }

    internal sealed record Result(string Source, ImmutableArray<ValidatorModel> Models, ImmutableArray<Diagnostic> Diagnostics)
    {
        public ValidatorModel Model => Models[Models.Length - 1];

        public ValidatorModel Validator(string name) => Models.Single(m => m.FullyQualifiedName.EndsWith("." + name, StringComparison.Ordinal) || m.FullyQualifiedName == "global::" + name);

        public ImmutableArray<RuleNodeModel> Nodes => Model.Nodes.AsImmutableArray();

        public ChainModel Chain(int index = 0) => Nodes[index].Chain!;

        public RuleCallModel Rule(int chain = 0, int rule = 0) => Chain(chain).Rules.AsImmutableArray()[rule];

        public IEnumerable<Diagnostic> WithId(string id) => Diagnostics.Where(d => d.Id == id);

        public string Located(Diagnostic diagnostic)
        {
            diagnostic.Location.GetLineSpan().Path.Should().Be(FilePath);
            return Source.Substring(diagnostic.Location.SourceSpan.Start, diagnostic.Location.SourceSpan.Length);
        }

        public Diagnostic AssertSingle(string id, string located)
        {
            Diagnostic diagnostic = WithId(id).Should().ContainSingle().Which;
            Located(diagnostic).Should().Be(located);
            return diagnostic;
        }

        public void AssertNoDiagnostics() =>
            Diagnostics.Where(d => d.Id.StartsWith("IODINE", StringComparison.Ordinal)).Select(d => d.ToString()).Should().BeEmpty();
    }
}
