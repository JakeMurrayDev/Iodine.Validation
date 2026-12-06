using System.Collections.Immutable;
using System.Runtime.CompilerServices;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.Extensions.DependencyInjection;

namespace Iodine.Validation.Generator.Tests.Emitting;

public class DependencyInjectionEmitterTests
{
    private const string Probe = """
        public static class Probe
        {
            public static string[] Run()
            {
                var services = new global::Microsoft.Extensions.DependencyInjection.ServiceCollection();
                global::Microsoft.Extensions.DependencyInjection.IodineValidatorsServiceCollectionExtensions.AddIodineValidators(services);
                global::Microsoft.Extensions.DependencyInjection.IodineValidatorsServiceCollectionExtensions.AddIodineValidators(services);
                var result = new global::System.Collections.Generic.List<string>();
                foreach (var d in services)
                {
                    result.Add(d.ServiceType.ToString() + " " + d.Lifetime + (d.ImplementationFactory is null ? "" : " factory"));
                }

                return result.ToArray();
            }
        }
        """;

    private static readonly ImmutableArray<RegistrationModel> Registrations =
    [
        new("global::Sample.AddressValidator", "global::Sample.Address", LifetimeKind.Singleton),
        new("global::Sample.LineValidator", "global::Sample.Line", LifetimeKind.Scoped),
        new("global::Sample.Outer<T>.NestedValidator", "global::Sample.Line", LifetimeKind.Singleton),
        new("global::Sample.CustomerValidator", "global::Sample.Customer", LifetimeKind.Transient),
        new("global::Sample.AccountValidator", "global::Sample.Account", LifetimeKind.Scoped, IsAsync: true),
    ];

    [Fact]
    public void Registrations_match_snapshot()
    {
        MatchSnapshot(DependencyInjectionEmitter.Emit(Registrations));
    }

    [Fact]
    public void Registers_each_validator_and_its_interface_once_with_its_lifetime()
    {
        string[] generated =
        [
            .. new[] { ValidatorEmitterTests.AddressModel(), ValidatorEmitterTests.LineModel(), ValidatorEmitterTests.NamedModel(), ValidatorEmitterTests.CustomerModel(), AsyncEmitterTests.AccountModel() }.Select(EmitterHarness.Emit),
            DependencyInjectionEmitter.Emit(Registrations),
        ];

        CSharpCompilation compilation = EmitterHarness.Compile(
            ValidatorEmitterTests.Types + "\n" + AsyncEmitterTests.Types + "\n" + Probe,
            generated,
            [MetadataReference.CreateFromFile(typeof(IServiceCollection).Assembly.Location)]);
        EmitterHarness.AssertClean(compilation);

        EmitterHarness.Run(compilation).Should().Equal(
            "Sample.AddressValidator Singleton",
            "Iodine.Validation.IValidator`1[Sample.Address] Singleton factory",
            "Iodine.Validation.IAsyncValidator`1[Sample.Address] Singleton factory",
            "Sample.LineValidator Scoped",
            "Iodine.Validation.IValidator`1[Sample.Line] Scoped factory",
            "Iodine.Validation.IAsyncValidator`1[Sample.Line] Scoped factory",
            "Sample.CustomerValidator Transient",
            "Iodine.Validation.IValidator`1[Sample.Customer] Transient factory",
            "Iodine.Validation.IAsyncValidator`1[Sample.Customer] Transient factory",
            "Sample.AccountValidator Scoped",
            "Iodine.Validation.IAsyncValidator`1[Sample.Account] Scoped factory");
    }

    [Fact]
    public void Registrations_with_AspNetCore_match_snapshot()
    {
        MatchSnapshot(DependencyInjectionEmitter.Emit(Registrations, aspNetCore: true));
    }

    [Fact]
    public void Exposes_each_model_to_AspNetCore_when_it_is_referenced()
    {
        const string aspNetCore = """
            namespace Microsoft.Extensions.DependencyInjection
            {
                internal static class IodineAspNetCoreServiceCollectionExtensions
                {
                    internal static global::Microsoft.Extensions.DependencyInjection.IServiceCollection AddIodineValidatable<T>(this global::Microsoft.Extensions.DependencyInjection.IServiceCollection services)
                    {
                        global::Microsoft.Extensions.DependencyInjection.Extensions.ServiceCollectionDescriptorExtensions.TryAddSingleton<global::System.Collections.Generic.List<T>>(services);
                        return services;
                    }
                }
            }
            """;
        string[] generated =
        [
            .. new[] { ValidatorEmitterTests.AddressModel(), ValidatorEmitterTests.LineModel(), ValidatorEmitterTests.NamedModel(), ValidatorEmitterTests.CustomerModel(), AsyncEmitterTests.AccountModel() }.Select(EmitterHarness.Emit),
            DependencyInjectionEmitter.Emit(Registrations, aspNetCore: true),
            aspNetCore,
        ];

        CSharpCompilation compilation = EmitterHarness.Compile(
            ValidatorEmitterTests.Types + "\n" + AsyncEmitterTests.Types + "\n" + Probe,
            generated,
            [MetadataReference.CreateFromFile(typeof(IServiceCollection).Assembly.Location)]);
        EmitterHarness.AssertClean(compilation);

        EmitterHarness.Run(compilation).Should().Contain(
            [
                "System.Collections.Generic.List`1[Sample.Address] Singleton",
                "System.Collections.Generic.List`1[Sample.Line] Singleton",
                "System.Collections.Generic.List`1[Sample.Customer] Singleton",
                "System.Collections.Generic.List`1[Sample.Account] Singleton",
            ]);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Generator_calls_AspNetCore_only_when_it_is_referenced(bool referenced)
    {
        string source = """
            using Iodine.Validation;

            namespace Sample;

            public sealed record Item(string Name);

            [Validator]
            public sealed partial class ItemValidator : Validator<Item>
            {
                static void Rules(RuleSet<Item> r) => r.RuleFor(x => x.Name).NotEmpty();
            }
            """;
        CSharpCompilation compilation = GeneratorDriverHelper.Compile(source)
            .AddReferences(MetadataReference.CreateFromFile(typeof(IServiceCollection).Assembly.Location));
        if (referenced)
        {
            compilation = compilation.AddSyntaxTrees(GeneratorDriverHelper.Parse(
                "namespace Microsoft.Extensions.DependencyInjection { public static class IodineAspNetCoreServiceCollectionExtensions { } }",
                TestContext.Current.CancellationToken));
        }

        GeneratorDriverRunResult run = GeneratorDriverHelper.CreateDriver().RunGenerators(compilation, TestContext.Current.CancellationToken).GetRunResult();

        string registrations = run.GeneratedTrees.Single(t => t.FilePath.EndsWith("IodineValidators.DependencyInjection.g.cs", StringComparison.Ordinal)).ToString();
        registrations.Contains("AddIodineValidatable<global::Sample.Item>(services);", StringComparison.Ordinal).Should().Be(referenced);
    }

    private static void MatchSnapshot(string actual, [CallerFilePath] string testFile = "", [CallerMemberName] string testName = "") =>
        Snapshot.Match(actual, testFile, testName);
}
