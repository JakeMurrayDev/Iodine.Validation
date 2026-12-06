using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Iodine.Validation.Generator.Tests.Emitting;

public class RuleStubTests
{
    private const string RulesSource = """
        using System;
        using System.Numerics;
        using Iodine.Validation;

        namespace Shop.Rules;

        public static class SkuRules
        {
            [Rule(Code = "Sku", Message = "{DisplayName} must be a valid SKU.")]
            public static bool IsSku(string value) => value.Length == 8 && char.IsLetter(value[0]);

            [Rule(Message = "{DisplayName} must be a multiple of {Factor}.")]
            public static bool MultipleOf(int value, int factor) => value % factor == 0;

            [Rule]
            public static bool StartsWithText(ReadOnlySpan<char> value, ReadOnlySpan<char> prefix) => value.StartsWith(prefix);

            [Rule]
            public static bool Positive<T>(in T value)
                where T : struct, INumber<T> => value > T.Zero;

            [Rule]
            public static bool Between<TModel>(TModel value, TModel from, TModel @fixed)
                where TModel : IComparable<TModel> => value.CompareTo(from) >= 0 && value.CompareTo(@fixed) <= 0;

            [Rule]
            internal static bool Internal(string? value) => value is not null;
        }

        internal static class HiddenRules
        {
            [Rule]
            public static bool NotBlank(string? value) => !string.IsNullOrWhiteSpace(value);
        }
        """;

    private const string UsageSource = """
        using Iodine.Validation;
        using Shop.Rules;

        namespace Shop;

        public sealed record Order(string Sku, int Qty, int Factor, string Code, decimal Price, string? Note);

        public static class OrderRules
        {
            public static void Rules(RuleSet<Order> r)
            {
                r.RuleFor(x => x.Sku).IsSku().Internal();
                r.RuleFor(x => x.Qty).MultipleOf(4).Positive().Between(1, 10);
                r.RuleFor(x => x.Qty).MultipleOf(x => x.Factor).Between(x => x.Factor, x => 100);
                r.RuleFor(x => x.Code).StartsWithText("A").StartsWithText(x => x.Sku);
                r.RuleFor(x => x.Price).Positive();
                r.RuleFor(x => x.Note).NotBlank();
            }
        }
        """;

    private static readonly CSharpParseOptions ParseOptions =
        GeneratorDriverHelper.ParseOptions.WithDocumentationMode(DocumentationMode.Diagnose);

    public static TheoryData<string, string> InvalidRules() => new()
    {
        { "IODINE0100", "public static class R { [Rule] public bool M(int value) => true; }" },
        { "IODINE0101", "public static class R { [Rule] public static int M(int value) => 0; }" },
        { "IODINE0102", "public static class R { [Rule] public static bool M() => true; }" },
        { "IODINE0103", "public class R { [Rule] public static bool M(int value) => true; }" },
        { "IODINE0104", "public static class O { public static class R { [Rule] public static bool M(int value) => true; } }" },
        { "IODINE0105", "public static class R<T> { [Rule] public static bool M(int value) => true; }" },
        { "IODINE0106", "public static class R { [Rule] private static bool M(int value) => true; }" },
        { "IODINE0107", "public static class R { [Rule] public static bool M(ref int value, out int other) { other = 0; return true; } }" },
        { "IODINE0108", "public static class R { [Rule] public static System.Threading.Tasks.ValueTask<bool> M(int value) => default; }" },
        { "IODINE0102", "public static class R { [Rule] public static System.Threading.Tasks.ValueTask<bool> M(System.Threading.CancellationToken cancellationToken) => default; }" },
    };

    [Fact]
    public void Stubs_match_snapshot()
    {
        GeneratorDriver driver = CreateDriver().RunGenerators(Compile(RulesSource), TestContext.Current.CancellationToken);

        Snapshot.Match(driver);
    }

    [Fact]
    public void Stubs_bind_rule_calls_and_compile_cleanly()
    {
        CreateDriver().RunGeneratorsAndUpdateCompilation(Compile(RulesSource, UsageSource), out Compilation output, out ImmutableArray<Diagnostic> diagnostics, TestContext.Current.CancellationToken);

        diagnostics.Should().BeEmpty();
        EmitterHarness.AssertClean(output);
    }

    [Fact]
    public void Stubs_link_to_their_rules_and_follow_rule_accessibility()
    {
        CreateDriver().RunGeneratorsAndUpdateCompilation(Compile(RulesSource), out Compilation output, out _, TestContext.Current.CancellationToken);

        INamedTypeSymbol stubs = output.GetTypeByMetadataName("Shop.Rules.SkuRulesRuleBuilderExtensions")!;
        INamedTypeSymbol hidden = output.GetTypeByMetadataName("Shop.Rules.HiddenRulesRuleBuilderExtensions")!;

        stubs.DeclaredAccessibility.Should().Be(Accessibility.Public);
        hidden.DeclaredAccessibility.Should().Be(Accessibility.Internal);
        hidden.GetMembers("NotBlank").Single().DeclaredAccessibility.Should().Be(Accessibility.Internal);
        stubs.GetMembers("Internal").Single().DeclaredAccessibility.Should().Be(Accessibility.Internal);
        stubs.GetMembers("MultipleOf").Length.Should().Be(2);
        stubs.GetMembers("IsSku").Should().ContainSingle();

        foreach (IMethodSymbol stub in stubs.GetMembers().OfType<IMethodSymbol>().Where(m => m.MethodKind == MethodKind.Ordinary))
        {
            AttributeData link = stub.GetAttributes().Single(a => a.AttributeClass!.Name == "RuleStubAttribute");
            ((INamedTypeSymbol)link.ConstructorArguments[0].Value!).ToDisplayString().Should().Be("Shop.Rules.SkuRules");
            link.ConstructorArguments[1].Value.Should().Be(stub.Name);
            stub.IsExtensionMethod.Should().BeTrue();
        }

        IMethodSymbol between = stubs.GetMembers("Between").OfType<IMethodSymbol>().First();
        between.TypeParameters.Select(t => t.Name).Should().Equal("TModel1", "TModel");
        between.ReturnType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat).Should().Be("global::Iodine.Validation.IRuleBuilder<TModel1, TModel>");
    }

    [Fact]
    public void Async_rule_stubs_leave_out_the_cancellation_token()
    {
        Compilation compilation = Compile("""
            using System.Threading;
            using System.Threading.Tasks;
            using Iodine.Validation;

            namespace Good;

            public static class R
            {
                [Rule(Message = "{DisplayName} is unknown.")]
                public static ValueTask<bool> M(string? value, int min, CancellationToken cancellationToken) => default;
            }
            """);
        IMethodSymbol method = compilation.GetSymbolsWithName("M", SymbolFilter.Member, TestContext.Current.CancellationToken).OfType<IMethodSymbol>().Single();

        RuleStubModel model = RuleStubParser.Parse(method, TestContext.Current.CancellationToken);
        string stubs = string.Concat(RuleStubEmitter.Emit([model]).Select(s => s.Source));

        model.Diagnostics.AsImmutableArray().Should().BeEmpty();
        stubs.Should().Contain("int min)");
        stubs.Should().NotContain("CancellationToken");
    }

    [Theory]
    [MemberData(nameof(InvalidRules))]
    public void Invalid_rule_methods_report_a_diagnostic_and_get_no_stub(string id, string declaration)
    {
        Compilation compilation = Compile("using Iodine.Validation;\nnamespace Bad;\n" + declaration);
        IMethodSymbol method = compilation.GetSymbolsWithName("M", SymbolFilter.Member, TestContext.Current.CancellationToken).OfType<IMethodSymbol>().Single();

        RuleStubModel model = RuleStubParser.Parse(method, TestContext.Current.CancellationToken);

        DiagnosticModel diagnostic = model.Diagnostics.AsImmutableArray().First(d => d.Id == id);
        Path.GetFileName(diagnostic.FilePath).Should().Be("Rules.cs");
        RuleStubDiagnostics.All.Should().Contain(d => d.Id == id);
        RuleStubEmitter.Emit([model]).Should().BeEmpty();
    }

    [Fact]
    public void Rule_shape_diagnostics_are_errors_in_their_range()
    {
        RuleStubDiagnostics.All.Should().AllSatisfy(d =>
        {
            d.Id.Should().MatchRegex("^IODINE01[0-9]{2}$");
            d.DefaultSeverity.Should().Be(DiagnosticSeverity.Error);
        });
        RuleStubDiagnostics.All.Select(d => d.Id).Distinct().Count().Should().Be(RuleStubDiagnostics.All.Length);
    }

    private static CSharpCompilation Compile(params string[] sources) =>
        CSharpCompilation.Create(
            "Rules",
            sources.Select((s, i) => CSharpSyntaxTree.ParseText(s, ParseOptions, path: i == 0 ? "Rules.cs" : "User.cs")),
            [
                .. ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator).Select(p => MetadataReference.CreateFromFile(p)),
                MetadataReference.CreateFromFile(typeof(Validator<>).Assembly.Location),
            ],
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));

    private static GeneratorDriver CreateDriver() =>
        CSharpGeneratorDriver.Create([new ValidatorGenerator().AsSourceGenerator()], parseOptions: ParseOptions);
}
