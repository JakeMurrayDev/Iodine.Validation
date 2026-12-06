using System.Collections.Immutable;
using Microsoft.CodeAnalysis;

namespace Iodine.Validation.Generator.Tests.Parsing;

public class CaseParsingTests
{
    private const string Prelude = """
        using System;
        using System.Collections.Generic;
        using System.Runtime.CompilerServices;
        using Iodine.Validation;
        using TestRules;

        namespace Sample;

        public sealed record Card(string Number);

        public readonly record struct Cash(int Amount);

        public readonly record struct Cheque(string Bank);

        public union Payment(Card, Cash);

        [Union]
        public readonly struct Shape : IUnion
        {
            private readonly object? _value;

            public Shape(Card card) => _value = card;

            public Shape(Cash cash) => _value = cash;

            public object? Value => _value;

            public bool TryGetValue(out Cash cash)
            {
                cash = _value is Cash c ? c : default;
                return _value is Cash;
            }
        }

        public abstract record Animal(string Name);

        public record Dog(string Name, int Barks) : Animal(Name);

        public sealed record Puppy(string Name, int Barks) : Dog(Name, Barks);

        public sealed record Cat(string Name) : Animal(Name);

        public sealed record Owner(string Name, Payment Payment, Payment? Backup, Shape Shape, Animal? Pet, List<Animal> Pets);

        [Validator]
        public sealed partial class CardValidator : Validator<Card>
        {
            static void Rules(RuleSet<Card> r) => r.RuleFor(x => x.Number).Present();
        }

        """;

    [Fact]
    public void Chain_cases_on_a_keyword_union_test_Value()
    {
        ParserHarness.Result result = RunRules("""
            r.RuleFor(x => x.Payment)
                .Case<Card>(c => c.RuleFor(x => x.Number).Present())
                .Case<Cash>(_ => { });
            """);

        result.AssertNoDiagnostics();
        RuleCallModel rule = result.Rule();
        rule.Kind.Should().Be(RuleCallKind.Cases);
        CaseSwitchModel cases = rule.Cases!;
        cases.UnwrapNull.Should().BeFalse();
        cases.Cases.AsImmutableArray().Select(c => (c.CaseType, c.Dispatch)).Should().Equal(
            [("global::Sample.Card", CaseDispatch.UnionValue), ("global::Sample.Cash", CaseDispatch.UnionValue)]);
        cases.Cases.AsImmutableArray()[1].Nodes.AsImmutableArray().Should().BeEmpty();
    }

    [Fact]
    public void Case_bodies_are_parsed_against_the_case_type()
    {
        ParserHarness.Result result = RunRules("r.RuleFor(x => x.Payment).Case<Card>(c => c.RuleFor(x => x.Number).Present()).Case<Cash>(_ => { });");

        ChainModel chain = result.Rule().Cases!.Cases.AsImmutableArray()[0].Nodes.AsImmutableArray().Should().ContainSingle().Which.Chain!;
        chain.ValueExpression.Should().Be("__instance.Number");
        chain.Path.Should().Be("Number");
        chain.Rules.AsImmutableArray()[0].Descriptor!.LocalizationKeys.AsImmutableArray()[0].Should().Be("Card_Number_Present_Error");
    }

    [Fact]
    public void Hand_written_unions_use_TryGetValue_where_declared()
    {
        ParserHarness.Result result = RunRules("r.RuleFor(x => x.Shape).Case<Card>(c => c.Include<CardValidator>()).Case<Cash>(_ => { });");

        result.AssertNoDiagnostics();
        result.Rule().Cases!.Cases.AsImmutableArray().Select(c => c.Dispatch).Should().Equal([CaseDispatch.UnionValue, CaseDispatch.UnionTryGetValue]);
        result.Rule().Cases!.Cases.AsImmutableArray()[0].Nodes.AsImmutableArray()[0].Kind.Should().Be(RuleNodeKind.Include);
    }

    [Fact]
    public void Nullable_unions_are_unwrapped()
    {
        ParserHarness.Result result = RunRules("r.RuleFor(x => x.Backup).Case<Card>(_ => { }).Case<Cash>(_ => { });");

        result.AssertNoDiagnostics();
        result.Rule().Cases!.UnwrapNull.Should().BeTrue();
    }

    [Fact]
    public void Hierarchy_cases_use_type_tests()
    {
        ParserHarness.Result result = RunRules("r.RuleForEach(x => x.Pets).Case<Puppy>(_ => { }).Case<Dog>(d => d.RuleFor(x => x.Barks).Exceeds(0));");

        result.AssertNoDiagnostics();
        CaseSwitchModel cases = result.Rule().Cases!;
        cases.UnwrapNull.Should().BeFalse();
        cases.Cases.AsImmutableArray().Select(c => c.Dispatch).Should().Equal([CaseDispatch.TypeTest, CaseDispatch.TypeTest]);
    }

    [Fact]
    public void Top_level_cases_group_into_one_node()
    {
        ParserHarness.Result result = ParserHarness.Run(Prelude + """
            [Validator]
            public sealed partial class AnimalValidator : Validator<Animal>
            {
                static void Rules(RuleSet<Animal> r)
                {
                    r.RuleFor(x => x.Name).Present();
                    r.Case<Dog>(d => d.RuleFor(x => x.Barks).Exceeds(0));
                    r.Case<Cat>(c => c.RuleSet(Sets.Strict, s => s.RuleFor(x => x.Name).MaxChars(3)));
                }
            }
            """);

        result.AssertNoDiagnostics();
        ImmutableArray<RuleNodeModel> nodes = result.Validator("AnimalValidator").Nodes.AsImmutableArray();
        nodes.Select(n => n.Kind).Should().Equal([RuleNodeKind.Chain, RuleNodeKind.Cases]);
        nodes[1].Cases!.Cases.AsImmutableArray()[1].Nodes.AsImmutableArray()[0].Kind.Should().Be(RuleNodeKind.RuleSet);
        result.Validator("AnimalValidator").SetNames.AsImmutableArray().Should().Equal(["Strict"]);
    }

    [Fact]
    public void Explicitly_typed_case_lambdas_infer_the_case_type()
    {
        ParserHarness.Result result = RunRules("r.RuleFor(x => x.Pet).Case((RuleSet<Cat> c) => c.RuleFor(x => x.Name).Present());");

        result.AssertNoDiagnostics();
        result.Rule().Cases!.Cases.AsImmutableArray()[0].CaseType.Should().Be("global::Sample.Cat");
    }

    [Fact]
    public void Unknown_case_types_are_left_to_the_compiler()
    {
        ParserHarness.Result result = RunRules("r.RuleFor(x => x.Pet).Case<NoSuchType>(_ => { }).Case<Dog>(_ => { });");

        result.AssertNoDiagnostics();
        result.Rule().Cases!.Cases.AsImmutableArray().Select(c => c.CaseType).Should().Equal(["global::Sample.Dog"]);
    }

    [Fact]
    public void Case_blocks_cannot_capture_outer_parameters()
    {
        ParserHarness.Result result = RunRules("r.RuleFor(x => x.Pet).Case<Dog>(d => d.Must(y => y.Name == r.ToString()));");

        result.WithId("IODINE0041").Should().ContainSingle();
    }

    [Fact]
    public void Modifiers_after_cases_have_no_rule()
    {
        ParserHarness.Result result = RunRules("r.RuleFor(x => x.Pet).Case<Dog>(_ => { }).WithMessage(\"m\");");

        result.AssertSingle("IODINE0045", "WithMessage");
    }

    [Fact]
    public void Case_block_must_be_a_lambda()
    {
        ParserHarness.Result result = RunRules("r.RuleFor(x => x.Pet).Case<Dog>(null!);");

        result.WithId("IODINE0012").Should().ContainSingle();
    }

    [Fact]
    public void IODINE0120_case_must_be_a_union_case()
    {
        ParserHarness.Result result = RunRules("r.RuleFor(x => x.Payment).Case<Card>(_ => { }).Case<Cash>(_ => { }).Case<Cheque>(_ => { });");

        Diagnostic diagnostic = result.AssertSingle("IODINE0120", "Cheque");
        diagnostic.GetMessage().Should().Contain("'Sample.Card', 'Sample.Cash'");
        result.Rule().Cases!.Cases.Length.Should().Be(2);
    }

    [Fact]
    public void IODINE0121_case_must_derive_from_the_value_type()
    {
        ParserHarness.Result result = RunRules("r.RuleFor(x => x.Pet).Case<Card>(_ => { }).Case<Animal>(_ => { });");

        result.WithId("IODINE0121").Select(result.Located).Should().Equal(["Card", "Animal"]);
    }

    [Fact]
    public void IODINE0121_structs_that_are_not_unions_have_no_cases()
    {
        ParserHarness.Result result = RunRules("r.RuleFor(x => x.Name).Case<Card>(_ => { });");

        result.AssertSingle("IODINE0121", "Card");
    }

    [Fact]
    public void IODINE0122_duplicate_case()
    {
        ParserHarness.Result result = RunRules("r.RuleFor(x => x.Payment).Case<Card>(_ => { }).Case<Cash>(_ => { }).Case<Card>(_ => { });");

        result.WithId("IODINE0122").Should().ContainSingle();
        result.Rule().Cases!.Cases.Length.Should().Be(2);
    }

    [Fact]
    public void IODINE0123_case_after_its_base_case_is_unreachable()
    {
        ParserHarness.Result result = RunRules("r.RuleFor(x => x.Pet).Case<Dog>(_ => { }).Case<Puppy>(_ => { });");

        Diagnostic diagnostic = result.AssertSingle("IODINE0123", "Puppy");
        diagnostic.GetMessage().Should().Contain("Case<Sample.Dog>");
    }

    [Fact]
    public void IODINE0124_missing_union_cases_warn()
    {
        ParserHarness.Result result = RunRules("r.RuleFor(x => x.Payment).Case<Card>(c => c.RuleFor(x => x.Number).Present());");

        Diagnostic diagnostic = result.AssertSingle("IODINE0124", "Case<Card>");
        diagnostic.Severity.Should().Be(DiagnosticSeverity.Warning);
        diagnostic.GetMessage().Should().Contain("'Sample.Cash'");
        result.Rule().Cases!.Cases.Length.Should().Be(1);
    }

    [Fact]
    public void IODINE0124_top_level_union_cases_warn()
    {
        ParserHarness.Result result = ParserHarness.Run(Prelude + """
            [Validator]
            public sealed partial class PaymentValidator : Validator<Payment>
            {
                static void Rules(RuleSet<Payment> r) => r.Case<Cash>(_ => { });
            }
            """);

        result.AssertSingle("IODINE0124", "Case<Cash>").GetMessage().Should().Contain("'Sample.Card'");
    }

    [Fact]
    public void IODINE0125_case_blocks_must_be_consecutive_in_a_chain()
    {
        ParserHarness.Result result = RunRules("r.RuleFor(x => x.Pet).Case<Dog>(_ => { }).Must(p => p != null).Case<Cat>(_ => { });");

        result.WithId("IODINE0125").Should().ContainSingle();
    }

    [Fact]
    public void IODINE0125_case_statements_must_be_consecutive()
    {
        ParserHarness.Result result = ParserHarness.Run(Prelude + """
            [Validator]
            public sealed partial class AnimalValidator : Validator<Animal>
            {
                static void Rules(RuleSet<Animal> r)
                {
                    r.Case<Dog>(_ => { });
                    r.RuleFor(x => x.Name).Present();
                    r.Case<Cat>(_ => { });
                }
            }
            """);

        result.WithId("IODINE0125").Should().ContainSingle();
    }

    [Fact]
    public void IODINE0126_rule_sets_are_not_allowed_in_chain_cases()
    {
        ParserHarness.Result result = RunRules("r.RuleFor(x => x.Pet).Case<Dog>(d => d.RuleSet(Sets.Strict, s => s.RuleFor(x => x.Barks).Exceeds(0)));");

        result.AssertSingle("IODINE0126", "RuleSet");
        result.Rule().Cases!.Cases.AsImmutableArray()[0].Nodes.AsImmutableArray().Should().BeEmpty();
    }

    private static ParserHarness.Result RunRules(string rules) =>
        ParserHarness.Run(Prelude + "[Validator] public sealed partial class OwnerValidator : Validator<Owner> { static void Rules(RuleSet<Owner> r) { " + rules + " } }");
}
