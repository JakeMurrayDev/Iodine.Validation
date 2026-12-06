using System.Collections.Immutable;
using System.Reflection;
using System.Runtime.Loader;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Iodine.Validation.Generator.Tests.Emitting;

public class CrossAssemblyTests
{
    private const string LibrarySource = """
        using Iodine.Validation;

        namespace Library;

        public interface IAudited
        {
            string? Author { get; }
        }

        public sealed record Address(string City, string? PostCode);

        [Validator]
        public sealed partial class AddressValidator : Validator<Address>
        {
            static void Rules(RuleSet<Address> r)
            {
                r.RuleFor(x => x.City).NotEmpty();
                r.RuleSet(Sets.Strict, s => s.RuleFor(x => x.PostCode).NotNull());
            }
        }

        [Validator]
        public sealed partial class AuditedValidator : Validator<IAudited>
        {
            static void Rules(RuleSet<IAudited> r)
            {
                r.RuleFor(x => x.Author).NotEmpty();
            }
        }
        """;

    private const string AppSource = """
        using Iodine.Validation;
        using Library;

        namespace App;

        public sealed record Order(string? Author, Address? Shipping, Address[] Stops) : IAudited;

        [Validator]
        public sealed partial class OrderValidator : Validator<Order>
        {
            static void Rules(RuleSet<Order> r)
            {
                r.Include<AuditedValidator>();
                r.RuleFor(x => x.Shipping).SetValidator<AddressValidator>();
                r.RuleForEach(x => x.Stops).SetValidator<AddressValidator>();
                r.RuleSet(Sets.Strict, s => s.RuleFor(x => x.Stops).MinCount(1));
            }
        }

        public static class Probe
        {
            public static string[] Run()
            {
                var valid = new Order("Ann", new Address("Paris", "75001"), [new Address("Lyon", "69001")]);
                var invalid = new Order("", new Address("", null), [new Address("Nice", null)]);
                return
                [
                    Format(OrderValidator.Instance.Validate(valid)),
                    Format(OrderValidator.Instance.Validate(invalid)),
                    Format(OrderValidator.Instance.Validate(invalid, OrderValidator.Sets.Default | OrderValidator.Sets.Strict)),
                    Allocated(valid).ToString(global::System.Globalization.CultureInfo.InvariantCulture),
                ];
            }

            private static long Allocated(Order order)
            {
                for (int i = 0; i < 3; i++)
                {
                    OrderValidator.Instance.Validate(order, OrderValidator.Sets.Default | OrderValidator.Sets.Strict);
                }

                long before = global::System.GC.GetAllocatedBytesForCurrentThread();
                OrderValidator.Instance.Validate(order, OrderValidator.Sets.Default | OrderValidator.Sets.Strict);
                return global::System.GC.GetAllocatedBytesForCurrentThread() - before;
            }

            private static string Format(ValidationResult result)
            {
                var parts = new global::System.Collections.Generic.List<string>();
                foreach (ValidationError e in result.Errors)
                {
                    parts.Add(e.Path + ":" + e.Code);
                }

                return (result.IsValid ? "valid" : "invalid") + "[" + string.Join(", ", parts) + "]";
            }
        }
        """;

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Composes_child_and_included_validators_from_a_referenced_assembly(bool compilationReference)
    {
        Compilation library = Generate("Library", LibrarySource, []);
        byte[] libraryImage = EmitImage(library);
        MetadataReference reference = compilationReference
            ? library.ToMetadataReference()
            : MetadataReference.CreateFromImage(libraryImage);

        Compilation app = Generate("App", AppSource, [reference]);
        string[] output = Run(libraryImage, EmitImage(app));

        output.Should().Equal(
            "valid[]",
            "invalid[Author:NotEmpty, Shipping.City:NotEmpty]",
            "invalid[Author:NotEmpty, Shipping.City:NotEmpty, Shipping.PostCode:NotNull, Stops[0].PostCode:NotNull]",
            "0");
    }

    private const string AsyncLibrarySource = """
        using System.Threading;
        using System.Threading.Tasks;
        using Iodine.Validation;

        namespace Library;

        public sealed record Address(string City, string? PostCode);

        public static class PostCodes
        {
            [Rule(Message = "{DisplayName} doesn't exist.")]
            public static async ValueTask<bool> PostCodeExists(string? postCode, CancellationToken cancellationToken)
            {
                await Task.Yield();
                return postCode != "00000";
            }
        }

        [Validator]
        public sealed partial class AddressValidator : Validator<Address>
        {
            static void Rules(RuleSet<Address> r)
            {
                r.RuleFor(x => x.City).NotEmpty();
                r.RuleFor(x => x.PostCode).PostCodeExists();
            }
        }
        """;

    private const string AsyncAppSource = """
        using Iodine.Validation;
        using Library;

        namespace App;

        public sealed record Order(string? Author, Address? Shipping, Address[] Stops);

        [Validator]
        public sealed partial class OrderValidator : Validator<Order>
        {
            static void Rules(RuleSet<Order> r)
            {
                r.RuleFor(x => x.Author).NotEmpty();
                r.RuleFor(x => x.Shipping).SetValidator<AddressValidator>();
                r.RuleForEach(x => x.Stops).SetValidator<AddressValidator>();
            }
        }

        public static class Probe
        {
            public static string[] Run()
            {
                return
                [
                    Format(new Order("Ann", new Address("Paris", "75001"), [new Address("Lyon", "00000")])),
                    Format(new Order("", new Address("Paris", "00000"), [])),
                    typeof(IValidator<Order>).IsAssignableFrom(typeof(OrderValidator)) ? "sync" : "async only",
                ];
            }

            private static string Format(Order order)
            {
                ValidationResult result = OrderValidator.Instance.ValidateAsync(order).AsTask().GetAwaiter().GetResult();
                var parts = new global::System.Collections.Generic.List<string>();
                foreach (ValidationError e in result.Errors)
                {
                    parts.Add(e.Path + ":" + e.Code);
                }

                return (result.IsValid ? "valid" : "invalid") + "[" + string.Join(", ", parts) + "]";
            }
        }
        """;

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Async_validators_from_a_referenced_assembly_make_their_parents_async(bool compilationReference)
    {
        Compilation library = Generate("Library", AsyncLibrarySource, []);
        byte[] libraryImage = EmitImage(library);
        MetadataReference reference = compilationReference
            ? library.ToMetadataReference()
            : MetadataReference.CreateFromImage(libraryImage);

        Compilation app = Generate("App", AsyncAppSource, [reference]);
        string[] output = Run(libraryImage, EmitImage(app));

        output.Should().Equal(
            "invalid[Stops[0].PostCode:PostCodeExists]",
            "invalid[Author:NotEmpty]",
            "async only");
    }

    [Fact]
    public void Reports_a_referenced_type_that_is_not_a_validator()
    {
        Compilation library = Generate("Library", LibrarySource, []);
        const string source = """
            using Iodine.Validation;
            using Library;

            namespace App;

            public sealed record Order(Address Shipping);

            [Validator]
            public sealed partial class OrderValidator : Validator<Order>
            {
                static void Rules(RuleSet<Order> r)
                {
                    r.RuleFor(x => x.Shipping).SetValidator<Address>();
                }
            }
            """;

        GeneratorDriverHelper.CreateDriver().RunGeneratorsAndUpdateCompilation(
            Compile("App", source, [MetadataReference.CreateFromImage(EmitImage(library))]),
            out _,
            out ImmutableArray<Diagnostic> diagnostics,
            TestContext.Current.CancellationToken);

        diagnostics.Select(d => d.Id).Should().Equal("IODINE0060");
    }

    private static Compilation Generate(string name, string source, IEnumerable<MetadataReference> references)
    {
        GeneratorDriverHelper.CreateDriver().RunGeneratorsAndUpdateCompilation(
            Compile(name, source, references),
            out Compilation output,
            out ImmutableArray<Diagnostic> diagnostics,
            TestContext.Current.CancellationToken);
        diagnostics.Should().BeEmpty();
        EmitterHarness.AssertClean(output);
        return output;
    }

    private static CSharpCompilation Compile(string name, string source, IEnumerable<MetadataReference> references) =>
        CSharpCompilation.Create(
            name,
            [GeneratorDriverHelper.Parse(source)],
            [
                .. ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator).Select(p => MetadataReference.CreateFromFile(p)),
                MetadataReference.CreateFromFile(typeof(Validator<>).Assembly.Location),
                .. references,
            ],
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable, optimizationLevel: OptimizationLevel.Release));

    private static byte[] EmitImage(Compilation compilation)
    {
        using var stream = new MemoryStream();
        var result = compilation.Emit(stream, cancellationToken: TestContext.Current.CancellationToken);
        result.Success.Should().BeTrue(string.Join("\n", result.Diagnostics));
        return stream.ToArray();
    }

    private static string[] Run(byte[] library, byte[] app)
    {
        var context = new AssemblyLoadContext("CrossAssembly", isCollectible: true);
        try
        {
            context.LoadFromStream(new MemoryStream(library));
            Assembly assembly = context.LoadFromStream(new MemoryStream(app));
            return (string[])assembly.GetType("App.Probe")!.GetMethod("Run")!.Invoke(null, null)!;
        }
        finally
        {
            context.Unload();
        }
    }
}
