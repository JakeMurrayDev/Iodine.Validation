using Microsoft.CodeAnalysis;

namespace Iodine.Validation.Generator.Tests.Parsing;

public class DiagnosticTests
{
    private const string Prelude = """
        using System;
        using Iodine.Validation;
        using TestRules;

        namespace Sample;

        public sealed record Address(string City);

        public sealed record Person(string Name, int Age, bool Flag, Address? Address, string[] Tags);

        public static class Helpers
        {
            public static readonly Func<string, bool> Predicate = static v => v.Length > 0;

            public static readonly string Text = "Text";
        }

        public static class Ranges
        {
            public static int Floor { get; } = 1;

            [Rule]
            public static bool Between(int value, int low, int high) => value >= low && value <= high;
        }

        """;

    [Fact]
    public void IODINE0001_validator_must_be_partial()
    {
        ParserHarness.Result result = Run("[Validator] public sealed class PersonValidator : Validator<Person> { static void Rules(RuleSet<Person> r) { } }");

        result.AssertSingle("IODINE0001", "PersonValidator");
        result.Model.ModelType.Should().BeNull();
    }

    [Fact]
    public void IODINE0001_containing_types_must_be_partial()
    {
        ParserHarness.Result result = Run("public static class Outer { [Validator] public sealed partial class PersonValidator : Validator<Person> { static void Rules(RuleSet<Person> r) { } } }");

        result.AssertSingle("IODINE0001", "Outer");
        result.Model.ModelType.Should().BeNull();
    }

    [Fact]
    public void IODINE0002_validator_must_be_sealed()
    {
        ParserHarness.Result result = Run("[Validator] public partial class PersonValidator : Validator<Person> { static void Rules(RuleSet<Person> r) { } }");

        result.AssertSingle("IODINE0002", "PersonValidator");
        result.Model.ModelType.Should().Be("global::Sample.Person");
    }

    [Fact]
    public void IODINE0003_validator_must_derive_from_Validator()
    {
        ParserHarness.Result result = Run("[Validator] public sealed partial class PersonValidator { static void Rules(RuleSet<Person> r) { } }");

        result.AssertSingle("IODINE0003", "PersonValidator");
        result.Model.ModelType.Should().BeNull();
    }

    [Fact]
    public void IODINE0004_validator_must_declare_Rules()
    {
        ParserHarness.Result result = Run("[Validator] public sealed partial class PersonValidator : Validator<Person> { }");

        Diagnostic diagnostic = result.AssertSingle("IODINE0004", "PersonValidator");
        diagnostic.GetMessage().Should().Contain("static void Rules(RuleSet<Sample.Person> r)");
        result.Model.Nodes.AsImmutableArray().Should().BeEmpty();
    }

    [Fact]
    public void IODINE0005_Rules_must_have_the_contract_signature()
    {
        ParserHarness.Result result = Run("[Validator] public sealed partial class PersonValidator : Validator<Person> { void Rules(RuleSet<Person> r) { r.RuleFor(x => x.Name).Present(); } }");

        result.AssertSingle("IODINE0005", "Rules");
        result.Model.Nodes.AsImmutableArray().Should().BeEmpty();
    }

    [Fact]
    public void IODINE0006_only_one_Rules_method_is_read()
    {
        ParserHarness.Result result = Run("""
            [Validator]
            public sealed partial class PersonValidator : Validator<Person>
            {
                static void Rules(RuleSet<Person> r) { r.RuleFor(x => x.Name).Present(); }
                static void Rules(RuleSet<Person> s) { s.RuleFor(x => x.Name).Present(); }
            }
            """);

        Diagnostic diagnostic = result.AssertSingle("IODINE0006", "Rules");
        diagnostic.Location.SourceSpan.Start.Should().BeGreaterThan(result.Source.IndexOf("Rules(RuleSet<Person> r)", StringComparison.Ordinal));
        result.Model.Nodes.AsImmutableArray().Should().ContainSingle();
    }

    [Fact]
    public void IODINE0007_public_setters_are_reported_as_info()
    {
        ParserHarness.Result result = Run("""
            public sealed class Draft { public string Title { get; set; } = ""; }

            [Validator]
            public sealed partial class DraftValidator : Validator<Draft> { static void Rules(RuleSet<Draft> r) { } }
            """);

        Diagnostic diagnostic = result.AssertSingle("IODINE0007", "DraftValidator");
        diagnostic.Severity.Should().Be(DiagnosticSeverity.Info);
        diagnostic.GetMessage().Should().Contain("'Title'");
    }

    [Fact]
    public void IODINE0007_init_only_models_are_not_reported()
    {
        ParserHarness.Result result = RunRules("");

        result.WithId("IODINE0007").Should().BeEmpty();
    }

    [Fact]
    public void IODINE0010_statements_other_than_calls_are_rejected()
    {
        ParserHarness.Result result = RunRules("var limit = 3; r.RuleFor(x => x.Name).Present();");

        result.AssertSingle("IODINE0010", "var limit = 3;");
        result.Nodes.Should().ContainSingle();
    }

    [Fact]
    public void IODINE0011_calls_must_be_rooted_on_the_rule_set()
    {
        ParserHarness.Result result = RunRules("Console.WriteLine(); r.RuleFor(x => x.Name).Present();");

        result.AssertSingle("IODINE0011", "Console.WriteLine()");
        result.Nodes.Should().ContainSingle();
    }

    [Fact]
    public void IODINE0011_the_outer_rule_set_is_not_usable_inside_a_block()
    {
        ParserHarness.Result result = RunRules("r.When(x => x.Flag, w => r.RuleFor(x => x.Name).Present());");

        result.AssertSingle("IODINE0011", "r.RuleFor(x => x.Name).Present()");
    }

    [Fact]
    public void IODINE0012_rule_blocks_must_be_lambdas()
    {
        ParserHarness.Result result = RunRules("r.When(x => x.Flag, Shared);");

        result.AssertSingle("IODINE0012", "Shared");
    }

    [Fact]
    public void IODINE0013_chains_without_rules_are_reported()
    {
        ParserHarness.Result result = RunRules("r.RuleFor(x => x.Name).WithName(\"Full name\");");

        Diagnostic diagnostic = result.AssertSingle("IODINE0013", "r.RuleFor(x => x.Name)");
        diagnostic.Severity.Should().Be(DiagnosticSeverity.Warning);
        result.Nodes.Should().BeEmpty();
    }

    [Fact]
    public void IODINE0020_selectors_must_be_member_access_chains()
    {
        ParserHarness.Result result = RunRules("r.RuleFor(x => x.Name.Trim()).Present(); r.RuleFor(x => x.Name).Present();");

        result.AssertSingle("IODINE0020", "x => x.Name.Trim()");
        result.Nodes.Should().ContainSingle();
    }

    [Fact]
    public void IODINE0020_selector_arguments_must_be_member_access_chains()
    {
        ParserHarness.Result result = RunRules("r.RuleFor(x => x.Age).Exceeds(x => x.Age + 1);");

        result.AssertSingle("IODINE0020", "x => x.Age + 1");
    }

    [Fact]
    public void IODINE0030_unknown_rules_are_reported_and_dropped()
    {
        ParserHarness.Result result = RunRules("r.RuleFor(x => x.Name).Bogus().Present();");

        Diagnostic diagnostic = result.AssertSingle("IODINE0030", "Bogus");
        diagnostic.GetMessage().Should().Contain("'string'");
        result.Chain().Rules.AsImmutableArray().Should().ContainSingle();
    }

    [Fact]
    public void IODINE0030_rules_must_accept_the_value_type()
    {
        ParserHarness.Result result = RunRules("r.RuleFor(x => x.Age).MaxChars(3);");

        result.AssertSingle("IODINE0030", "MaxChars");
    }

    [Fact]
    public void IODINE0032_IsEnumName_needs_typeof_an_enumeration()
    {
        ParserHarness.Result result = RunRules("r.RuleFor(x => x.Name).IsEnumName(typeof(string));");

        result.AssertSingle("IODINE0032", "typeof(string)");
        result.Nodes.Should().BeEmpty();
    }

    [Fact]
    public void IsEnumName_case_flag_must_be_a_constant()
    {
        ParserHarness.Result result = RunRules("r.RuleFor(x => x.Name).IsEnumName(typeof(DayOfWeek), DateTime.Now.Second > 3);");

        result.AssertSingle("IODINE0031", "DateTime.Now.Second > 3");
    }

    [Fact]
    public void IODINE0031_rule_arguments_must_be_constants_static_members_or_selectors()
    {
        ParserHarness.Result result = RunRules("r.RuleFor(x => x.Name).MaxChars(DateTime.Now.Second);");

        result.AssertSingle("IODINE0031", "DateTime.Now.Second");
        result.Nodes.Should().BeEmpty();
    }

    [Fact]
    public void IODINE0031_params_arguments_must_be_constants()
    {
        ParserHarness.Result result = RunRules("r.RuleFor(x => x.Name).OneOf(\"a\", Helpers.Text);");

        result.AssertSingle("IODINE0031", "Helpers.Text");
        result.Model.StaticArgs.AsImmutableArray().Should().BeEmpty();
    }

    [Fact]
    public void IODINE0031_dropped_rules_leave_no_static_args()
    {
        ParserHarness.Result result = RunRules("r.RuleFor(x => x.Age).Between(Ranges.Floor, DateTime.Now.Second).Must(_ => true);");

        result.AssertSingle("IODINE0031", "DateTime.Now.Second");
        result.Model.StaticArgs.AsImmutableArray().Should().BeEmpty();
        result.Chain().Rules.AsImmutableArray().Should().ContainSingle().Which.FailureCondition.Should().Be("!(true)");
    }

    [Fact]
    public void IODINE0040_lambdas_must_have_expression_bodies()
    {
        ParserHarness.Result result = RunRules("r.RuleFor(x => x.Name).Must(v => { return v.Length > 0; });");

        result.AssertSingle("IODINE0040", "v => { return v.Length > 0; }");
    }

    [Fact]
    public void IODINE0041_lambdas_must_not_capture_the_rule_set()
    {
        ParserHarness.Result result = RunRules("r.Must(x => r != null);");

        result.AssertSingle("IODINE0041", "r");
        result.Nodes.Should().BeEmpty();
    }

    [Fact]
    public void IODINE0041_captures_are_found_after_unbound_rules()
    {
        ParserHarness.Result result = Run("""
            public static class LocalRules
            {
                [Rule]
                public static bool IsCode(string value) => value.Length == 3;
            }

            [Validator]
            public sealed partial class PersonValidator : Validator<Person>
            {
                static void Rules(RuleSet<Person> r)
                {
                    r.When(x => x.Flag, block => block.RuleFor(x => x.Name).IsCode().Must(v => v != block.ToString()));
                }
            }
            """);

        result.AssertSingle("IODINE0041", "block");
    }

    [Fact]
    public void IODINE0042_predicates_must_be_lambdas_or_method_groups()
    {
        ParserHarness.Result result = RunRules("r.RuleFor(x => x.Name).Must(Helpers.Predicate);");

        result.AssertSingle("IODINE0042", "Helpers.Predicate");
    }

    [Fact]
    public void IODINE0043_chain_conditions_must_precede_rules()
    {
        ParserHarness.Result result = RunRules("r.RuleFor(x => x.Name).Present().When(x => x.Flag);");

        result.AssertSingle("IODINE0043", "When");
        result.Chain().Condition.Should().BeNull();
    }

    [Fact]
    public void IODINE0044_modifier_arguments_must_be_constants()
    {
        ParserHarness.Result result = RunRules("r.RuleFor(x => x.Name).Present().WithMessage(Helpers.Text);");

        result.AssertSingle("IODINE0044", "Helpers.Text");
        result.Rule().Descriptor!.Template.Should().Be("{DisplayName} must not be empty.");
    }

    [Fact]
    public void IODINE0044_paths_must_be_constants()
    {
        ParserHarness.Result result = RunRules("r.RuleFor(x => x.Name).Present().WithPath(Helpers.Text);");

        result.AssertSingle("IODINE0044", "Helpers.Text");
        result.Chain().Path.Should().Be("Name");
        result.Chain().PathName.Should().Be("Name");
    }

    [Fact]
    public void IODINE0045_rule_modifiers_must_follow_a_rule()
    {
        ParserHarness.Result result = RunRules("r.RuleFor(x => x.Name).WithMessage(\"Required.\").Present();");

        result.AssertSingle("IODINE0045", "WithMessage");
        result.Rule().Descriptor!.Template.Should().Be("{DisplayName} must not be empty.");
    }

    [Fact]
    public void IODINE0045_rule_modifiers_cant_modify_child_validators()
    {
        ParserHarness.Result result = Run("""
            [Validator]
            public sealed partial class AddressValidator : Validator<Address> { static void Rules(RuleSet<Address> r) { } }

            [Validator]
            public sealed partial class PersonValidator : Validator<Person>
            {
                static void Rules(RuleSet<Person> r) { r.RuleFor(x => x.Address).SetValidator<AddressValidator>().WithCode("Bad"); }
            }
            """);

        result.AssertSingle("IODINE0045", "WithCode");
    }

    [Fact]
    public void IODINE0050_rule_sets_must_name_a_single_set()
    {
        ParserHarness.Result result = RunRules("r.RuleSet(Sets.Create | Sets.Update, s => s.RuleFor(x => x.Name).Present());");

        result.AssertSingle("IODINE0050", "Sets.Create | Sets.Update");
        result.Nodes.Should().BeEmpty();
    }

    [Fact]
    public void IODINE0060_children_must_be_validators()
    {
        ParserHarness.Result result = RunRules("r.RuleFor(x => x.Address).SetValidator<Address>();");

        result.AssertSingle("IODINE0060", "Address");
    }

    [Fact]
    public void IODINE0061_children_must_validate_the_member_type()
    {
        ParserHarness.Result result = Run("""
            [Validator]
            public sealed partial class AddressValidator : Validator<Address> { static void Rules(RuleSet<Address> r) { } }

            [Validator]
            public sealed partial class PersonValidator : Validator<Person>
            {
                static void Rules(RuleSet<Person> r) { r.RuleFor(x => x.Name).SetValidator<AddressValidator>(); }
            }
            """);

        result.AssertSingle("IODINE0061", "AddressValidator");
    }

    [Fact]
    public void IODINE0062_children_with_dependencies_need_a_member_on_the_parent()
    {
        ParserHarness.Result result = Run("""
            [Validator]
            public sealed partial class AddressValidator(IServiceProvider services) : Validator<Address>
            {
                static void Rules(RuleSet<Address> r) { }

                public IServiceProvider Services => services;
            }

            [Validator]
            public sealed partial class PersonValidator : Validator<Person>
            {
                static void Rules(RuleSet<Person> r) { r.RuleFor(x => x.Address).SetValidator<AddressValidator>(); }
            }
            """);

        result.AssertSingle("IODINE0062", "AddressValidator");
    }

    [Fact]
    public void IODINE0063_include_cycles_are_reported()
    {
        ParserHarness.Result result = Run("""
            [Validator]
            public sealed partial class FirstValidator : Validator<Person> { static void Rules(RuleSet<Person> r) { r.Include<SecondValidator>(); } }

            [Validator]
            public sealed partial class SecondValidator : Validator<Person> { static void Rules(RuleSet<Person> r) { r.Include<FirstValidator>(); } }
            """);

        Diagnostic[] cycles = [.. result.WithId("IODINE0063").OrderBy(d => d.Location.SourceSpan.Start)];
        cycles.Length.Should().Be(2);
        result.Located(cycles[0]).Should().Be("SecondValidator");
        cycles[0].GetMessage().Should().Contain("FirstValidator -> SecondValidator -> FirstValidator");
        result.Located(cycles[1]).Should().Be("FirstValidator");
    }

    [Fact]
    public void IODINE0063_self_includes_are_cycles()
    {
        ParserHarness.Result result = RunRules("r.Include<PersonValidator>();");

        result.AssertSingle("IODINE0063", "PersonValidator");
    }

    [Fact]
    public void Every_reported_id_has_a_descriptor()
    {
        DiagnosticDescriptors.All.Should().AllSatisfy(d => DiagnosticDescriptors.Get(d.Id).Should().BeSameAs(d));
        FluentActions.Invoking(() => DiagnosticDescriptors.Get("IODINE9999")).Should().Throw<ArgumentOutOfRangeException>();
    }

    private static ParserHarness.Result Run(string declarations) => ParserHarness.Run(Prelude + declarations);

    private static ParserHarness.Result RunRules(string rules) =>
        Run("[Validator] public sealed partial class PersonValidator : Validator<Person> { static void Rules(RuleSet<Person> r) { " + rules + " } static void Shared(RuleSet<Person> s) { } }");
}
