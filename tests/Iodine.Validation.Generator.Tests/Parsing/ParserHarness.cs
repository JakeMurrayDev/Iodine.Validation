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
                public static bool NotEmpty(string? value) => !string.IsNullOrEmpty(value);

                [Rule(Code = "MaxLen", Message = "{DisplayName} must be at most {MaxLength} characters.")]
                public static bool MaximumLength(string? value, int maxLength) => value is null || value.Length <= maxLength;

                [Rule]
                public static bool GreaterThan<T>(T value, T other) where T : IComparable<T> => value.CompareTo(other) > 0;

                [Rule]
                public static bool In<T>(T value, params T[] values) => Array.IndexOf(values, value) >= 0;

                [Rule]
                public static bool Matches(string? value, System.Text.RegularExpressions.Regex regex) => value is null || regex.IsMatch(value);

                [Rule]
                public static bool MinCount<T>(IEnumerable<T>? value, int min) => value is null || System.Linq.Enumerable.Count(value) >= min;
            }

            public static class CheckStubs
            {
                [RuleStub(typeof(Checks), "NotEmpty")]
                public static IRuleBuilder<T, string?> NotEmpty<T>(this IRuleBuilder<T, string?> builder) => builder;

                [RuleStub(typeof(Checks), "MaximumLength")]
                public static IRuleBuilder<T, string?> MaximumLength<T>(this IRuleBuilder<T, string?> builder, int maxLength) => builder;

                [RuleStub(typeof(Checks), "GreaterThan")]
                public static IRuleBuilder<T, TProperty> GreaterThan<T, TProperty>(this IRuleBuilder<T, TProperty> builder, TProperty other) where TProperty : IComparable<TProperty> => builder;

                [RuleStub(typeof(Checks), "GreaterThan")]
                public static IRuleBuilder<T, TProperty> GreaterThan<T, TProperty>(this IRuleBuilder<T, TProperty> builder, Func<T, TProperty> other) where TProperty : IComparable<TProperty> => builder;

                [RuleStub(typeof(Checks), "In")]
                public static IRuleBuilder<T, TProperty> In<T, TProperty>(this IRuleBuilder<T, TProperty> builder, params TProperty[] values) => builder;

                [RuleStub(typeof(Checks), "Matches")]
                public static IRuleBuilder<T, string?> Matches<T>(this IRuleBuilder<T, string?> builder, System.Text.RegularExpressions.Regex regex) => builder;

                [RuleStub(typeof(Checks), "MinCount")]
                public static IRuleBuilder<T, IEnumerable<TElement>?> MinCount<T, TElement>(this IRuleBuilder<T, IEnumerable<TElement>?> builder, int min) => builder;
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
        Assert.Null(run.Exception);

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
            Assert.Equal(FilePath, diagnostic.Location.GetLineSpan().Path);
            return Source.Substring(diagnostic.Location.SourceSpan.Start, diagnostic.Location.SourceSpan.Length);
        }

        public Diagnostic AssertSingle(string id, string located)
        {
            Diagnostic diagnostic = Assert.Single(WithId(id));
            Assert.Equal(located, Located(diagnostic));
            return diagnostic;
        }

        public void AssertNoDiagnostics() =>
            Assert.Empty(Diagnostics.Where(d => d.Id.StartsWith("IODINE", StringComparison.Ordinal)).Select(d => d.ToString()));
    }
}
