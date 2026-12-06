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

    private static void MatchSnapshot(string actual, [CallerFilePath] string testFile = "", [CallerMemberName] string testName = "") =>
        Snapshot.Match(actual, testFile, testName);
}
