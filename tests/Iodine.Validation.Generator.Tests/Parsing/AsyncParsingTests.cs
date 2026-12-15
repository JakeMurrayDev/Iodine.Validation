using Microsoft.CodeAnalysis;

namespace Iodine.Validation.Generator.Tests.Parsing;

public class AsyncParsingTests
{
    private const string Prelude = """
        using System.Collections.Generic;
        using System.Threading;
        using System.Threading.Tasks;
        using Iodine.Validation;

        namespace Sample;

        public sealed record Address(string City);

        public sealed record Person(string Name, int Age, Address? Address, List<string> Tags);

        public static class Remote
        {
            public static ValueTask<bool> IsFree(string value, CancellationToken cancellationToken) => new(true);

            public static ValueTask<bool> IsFreeFor(Person person, string value, CancellationToken cancellationToken) => new(true);

            public static ValueTask<bool> NoToken(string value) => new(true);

            public static bool Sync(string value) => true;
        }

        public class DbContext
        {
        }

        public sealed class ShopContext : DbContext
        {
        }

        [Validator]
        public sealed partial class AddressValidator : Validator<Address>
        {
            static void Rules(RuleSet<Address> r) => r.RuleFor(x => x.City).MustAsync(Remote.IsFree);
        }

        """;

    [Fact]
    public void MustAsync_method_group_and_lambda_become_awaited_checks()
    {
        ParserHarness.Result result = RunRules("""
            r.RuleFor(x => x.Name).MustAsync(Remote.IsFree);
            r.RuleFor(x => x.Name).MustAsync(Remote.IsFreeFor);
            r.RuleFor(x => x.Name).MustAsync((name, ct) => Remote.IsFree(name, ct));
            r.RuleFor(x => x.Name).MustAsync(async (name, ct) => await Remote.IsFree(name, ct) && name.Length > 1);
            """);

        result.AssertNoDiagnostics();
        result.Rule(0).IsAsync.Should().BeTrue();
        result.Rule(0).FailureCondition.Should().Be("!await global::Sample.Remote.IsFree(__value, __cancellationToken).ConfigureAwait(false)");
        result.Rule(1).FailureCondition.Should().Be("!await global::Sample.Remote.IsFreeFor(__instance, __value, __cancellationToken).ConfigureAwait(false)");
        result.Rule(2).FailureCondition.Should().Be("!await (Remote.IsFree(__value, __cancellationToken)).ConfigureAwait(false)");
        result.Rule(3).FailureCondition.Should().StartWith("!(await Remote.IsFree(__value, __cancellationToken)");
        result.Rule(0).Descriptor!.Code.Should().Be("MustAsync");
    }

    [Fact]
    public void Child_validators_with_async_rules_are_known_by_key()
    {
        ParserHarness.Result result = RunRules("r.RuleFor(x => x.Address).SetValidator<AddressValidator>();");

        result.AssertNoDiagnostics();
        result.Rule().Child!.Key.Should().Be("global::Sample.AddressValidator");
    }

    [Fact]
    public void Parallel_block_InParallel_and_EvenIfInvalid_are_recorded()
    {
        ParserHarness.Result result = RunRules("""
            r.Parallel(p =>
            {
                p.RuleFor(x => x.Name).MustAsync(Remote.IsFree).EvenIfInvalid();
                p.RuleForEach(x => x.Tags).MustAsync(Remote.IsFree).InParallel(maxDegree: 4);
            });
            """);

        result.AssertNoDiagnostics();
        RuleNodeModel block = result.Nodes.Should().ContainSingle().Which;
        block.Kind.Should().Be(RuleNodeKind.Parallel);
        block.Children.AsImmutableArray()[0].Chain!.EvenIfInvalid.Should().BeTrue();
        block.Children.AsImmutableArray()[1].Chain!.MaxDegree.Should().Be(4);
    }

    [Fact]
    public void AsyncExecution_Parallel_is_read_from_the_attribute()
    {
        ParserHarness.Result result = ParserHarness.Run(Prelude + """
            [Validator(AsyncExecution = AsyncExecution.Parallel)]
            public sealed partial class PersonValidator : Validator<Person>
            {
                static void Rules(RuleSet<Person> r) => r.RuleFor(x => x.Name).MustAsync(Remote.IsFree);
            }
            """);

        result.AssertNoDiagnostics();
        result.Model.ParallelExecution.Should().BeTrue();
    }

    [Fact]
    public void IODINE0108_MustAsync_check_needs_a_cancellation_token()
    {
        RunRules("r.RuleFor(x => x.Name).MustAsync(Remote.NoToken);").AssertSingle("IODINE0108", "Remote.NoToken");
    }

    [Fact]
    public void IODINE0109_MustAsync_check_must_be_async()
    {
        RunRules("r.RuleFor(x => x.Name).MustAsync((v, ct) => v.Length > 0);").AssertSingle("IODINE0109", "(v, ct) => v.Length > 0");
        RunRules("r.RuleFor(x => x.Name).MustAsync(Remote.Sync);").AssertSingle("IODINE0109", "Remote.Sync");
    }

    [Fact]
    public void IODINE0110_Must_check_must_not_be_async()
    {
        RunRules("r.RuleFor(x => x.Name).Must(Remote.IsFree);").AssertSingle("IODINE0110", "Remote.IsFree");
    }

    [Fact]
    public void IODINE0111_parallel_block_takes_only_chains()
    {
        ParserHarness.Result result = RunRules("r.Parallel(p => { p.RuleFor(x => x.Name).MustAsync(Remote.IsFree); p.Must(x => x.Age > 0); });");

        result.AssertSingle("IODINE0111", "p.Must(x => x.Age > 0)");
    }

    [Fact]
    public void IODINE0112_parallel_without_async_rules_warns()
    {
        Diagnostic block = RunRules("r.Parallel(p => p.RuleFor(x => x.Name).NotEmpty());").WithId("IODINE0112").Should().ContainSingle().Which;
        block.Severity.Should().Be(DiagnosticSeverity.Warning);

        ParserHarness.Result attribute = ParserHarness.Run(Prelude + """
            [Validator(AsyncExecution = AsyncExecution.Parallel)]
            public sealed partial class PersonValidator : Validator<Person>
            {
                static void Rules(RuleSet<Person> r) => r.RuleFor(x => x.Name).NotEmpty();
            }
            """);
        attribute.WithId("IODINE0112").Should().ContainSingle();
    }

    [Fact]
    public void IODINE0113_InParallel_needs_RuleForEach()
    {
        RunRules("r.RuleFor(x => x.Name).MustAsync(Remote.IsFree).InParallel(2);").WithId("IODINE0113").Should().ContainSingle();
    }

    [Fact]
    public void IODINE0114_InParallel_needs_a_positive_constant()
    {
        RunRules("r.RuleForEach(x => x.Tags).MustAsync(Remote.IsFree).InParallel(0);").AssertSingle("IODINE0114", "0");
    }

    [Fact]
    public void IODINE0115_EvenIfInvalid_without_async_rules_warns()
    {
        Diagnostic diagnostic = RunRules("r.RuleFor(x => x.Name).NotEmpty().EvenIfInvalid();").WithId("IODINE0115").Should().ContainSingle().Which;

        diagnostic.Severity.Should().Be(DiagnosticSeverity.Warning);
    }

    [Fact]
    public void IODINE0116_parallel_async_rules_beside_a_database_context_inform()
    {
        ParserHarness.Result result = ParserHarness.Run(Prelude + """
            [Validator]
            public sealed partial class PersonValidator(ShopContext shop) : Validator<Person>
            {
                public ShopContext Shop => shop;

                void Rules(RuleSet<Person> r) => r.RuleForEach(x => x.Tags).MustAsync(IsKnown).InParallel(4);

                private ValueTask<bool> IsKnown(string tag, CancellationToken cancellationToken) => new(Shop is not null);
            }
            """);

        Diagnostic diagnostic = result.WithId("IODINE0116").Should().ContainSingle().Which;
        diagnostic.Severity.Should().Be(DiagnosticSeverity.Info);
        diagnostic.GetMessage().Should().Contain("shop");
    }

    [Fact]
    public void IODINE0116_also_detects_a_primary_constructor_parameter_in_a_predicate()
    {
        ParserHarness.Result result = ParserHarness.Run(Prelude + """
            [Validator]
            public sealed partial class PersonValidator(ShopContext shop) : Validator<Person>
            {
                void Rules(RuleSet<Person> r) =>
                    r.RuleForEach(x => x.Tags).MustAsync((tag, ct) => new ValueTask<bool>(shop != null)).InParallel(4);
            }
            """);

        result.AssertSingle("IODINE0116", "MustAsync");
    }

    [Fact]
    public void IODINE0117_object_rules_cannot_be_async()
    {
        RunRules("r.MustAsync((x, ct) => Remote.IsFree(x.Name, ct));").WithId("IODINE0117").Should().ContainSingle();
    }

    private static ParserHarness.Result RunRules(string rules) =>
        ParserHarness.Run(Prelude + "[Validator] public sealed partial class PersonValidator : Validator<Person> { static void Rules(RuleSet<Person> r) { " + rules + " } }");
}
