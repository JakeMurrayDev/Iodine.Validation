using System.Collections.Immutable;

namespace Iodine.Validation.Generator.Tests.Parsing;

public class StructureParsingTests
{
    private const string Prelude = """
        using System;
        using System.Collections.Generic;
        using Iodine.Validation;
        using TestRules;

        namespace Sample;

        public sealed record Address(string City);

        public sealed record Period(DateTime Start, DateTime End);

        public sealed record Order(
            string Sku,
            int Quantity,
            int Minimum,
            bool IsCompany,
            bool IsGuest,
            DateTime Start,
            DateTime End,
            Address? Address,
            Period? Period,
            string[] Tags,
            List<Address> Lines,
            IReadOnlyList<string> Notes,
            HashSet<int> Codes);

        """;

    [Fact]
    public void Chain_conditions_are_inlined_and_combined()
    {
        ParserHarness.Result result = RunRules("r.RuleFor(x => x.Sku).When(x => x.IsCompany).Unless(IsGuest).Present();");

        result.AssertNoDiagnostics();
        result.Chain().Condition.Should().Be("(__instance.IsCompany) && !IsGuest(__instance)");
    }

    [Fact]
    public void Condition_blocks_nest()
    {
        ParserHarness.Result result = RunRules("""
            r.When(x => x.IsCompany, c =>
            {
                c.RuleFor(x => x.Sku).Present();
                c.Unless(x => x.IsGuest, g => g.RuleFor(x => x.Sku).MaxChars(8));
            });
            """);

        result.AssertNoDiagnostics();
        RuleNodeModel when = result.Nodes.Should().ContainSingle().Which;
        when.Kind.Should().Be(RuleNodeKind.Condition);
        when.Condition.Should().Be("(__instance.IsCompany)");
        ImmutableArray<RuleNodeModel> children = when.Children.AsImmutableArray();
        children[0].Kind.Should().Be(RuleNodeKind.Chain);
        children[1].Kind.Should().Be(RuleNodeKind.Condition);
        children[1].Condition.Should().Be("!(__instance.IsGuest)");
        children[1].Children.AsImmutableArray().Should().ContainSingle().Which.Kind.Should().Be(RuleNodeKind.Chain);
    }

    [Fact]
    public void Rule_sets_keep_their_position_and_collect_names()
    {
        ParserHarness.Result result = RunRules("""
            r.RuleSet(Sets.Create, s => s.RuleFor(x => x.Sku).Present());
            r.RuleFor(x => x.Sku).MaxChars(8);
            r.RuleSet(Sets.Update, s => { s.RuleSet(Sets.Create, c => c.RuleFor(x => x.Sku).Present()); });
            r.RuleSet(Sets.Default, s => s.RuleFor(x => x.Sku).Present());
            """);

        result.AssertNoDiagnostics();
        result.Model.SetNames.AsImmutableArray().Should().Equal("Create", "Update");
        result.Nodes.Select(n => n.Kind).Should().Equal(RuleNodeKind.RuleSet, RuleNodeKind.Chain, RuleNodeKind.RuleSet, RuleNodeKind.RuleSet);
        result.Nodes.Select(n => n.SetName).Should().Equal("Create", null, "Update", "Default");
        result.Nodes[2].Children.AsImmutableArray()[0].SetName.Should().Be("Create");
    }

    [Fact]
    public void Object_rules_have_root_descriptors()
    {
        ParserHarness.Result result = RunRules("""
            r.Must(x => x.Start < x.End).WithMessage("Start must precede end.").WithCode("Range").EvenIfPropertiesInvalid();
            r.Must(HasLines).WithSeverity(Severity.Info).WithName("Order");
            """);

        result.AssertNoDiagnostics();
        ObjectRuleModel range = result.Nodes[0].ObjectRule!;
        range.FailureCondition.Should().Be("!(__instance.Start < __instance.End)");
        range.EvenIfPropertiesInvalid.Should().BeTrue();
        range.Descriptor.Should().Be(new DescriptorModel("Range", "Order", "", "Start must precede end.", SeverityKind.Error, new(["Order_Range_Error", "Range_Error"]), default, null));

        ObjectRuleModel lines = result.Nodes[1].ObjectRule!;
        lines.FailureCondition.Should().Be("!HasLines(__instance)");
        lines.EvenIfPropertiesInvalid.Should().BeFalse();
        lines.Descriptor.Severity.Should().Be(SeverityKind.Info);
        lines.Descriptor.Code.Should().Be("Must");
    }

    [Fact]
    public void Must_supports_lambdas_and_method_groups()
    {
        ParserHarness.Result result = RunRules("""
            r.RuleFor(x => x.Quantity)
                .Must(q => q % 2 == 0)
                .Must((x, q) => q >= x.Minimum)
                .Must(IsPositive)
                .Must(Numbers.IsSmall)
                .Must(static q => Math.Abs(q) < 1000);
            """);

        result.AssertNoDiagnostics();
        result.Chain().Rules.AsImmutableArray().Select(r => r.FailureCondition).Should().Equal(
            "!(__value % 2 == 0)",
            "!(__value >= __instance.Minimum)",
            "!IsPositive(__value)",
            "!global::Sample.Numbers.IsSmall(__value)",
            "!(Math.Abs(__value) < 1000)");
    }

    [Fact]
    public void Lambda_rewriting_keeps_member_names_and_nested_lambdas()
    {
        ParserHarness.Result result = RunRules("r.RuleFor(x => x.Tags).Must((x, Tags) => Tags.Length > x.Quantity && Array.TrueForAll(Tags, Tags => Tags.Length > 0));");

        result.AssertNoDiagnostics();
        result.Rule().FailureCondition.Should().Be("!(__value.Length > __instance.Quantity && Array.TrueForAll(__value, Tags => Tags.Length > 0))");
    }

    [Fact]
    public void Selectors_null_guard_intermediates_and_skip_nullable_value()
    {
        ParserHarness.Result result = RunRules("""
            r.RuleFor(x => x.Address!.City).Present();
            r.RuleFor(x => x.Period!.End).Exceeds(x => x.Period!.Start);
            r.RuleFor(x => x.End).Exceeds(x => x.Start);
            """);

        result.AssertNoDiagnostics();
        ChainModel city = result.Chain(0);
        city.ValueExpression.Should().Be("__instance.Address.City");
        city.NullGuards.AsImmutableArray().Should().Equal("__instance.Address");
        city.Path.Should().Be("Address.City");
        city.Rules.AsImmutableArray()[0].Descriptor!.DisplayName.Should().Be("City");
        city.Rules.AsImmutableArray()[0].Descriptor!.PropertyName.Should().Be("Address.City");
        city.Rules.AsImmutableArray()[0].Descriptor!.LocalizationKeys.AsImmutableArray()[0].Should().Be("Order_Address_City_Present_Error");

        RuleCallModel periodRule = result.Rule(chain: 1);
        periodRule.FailureCondition.Should().Be("__instance.Period is not null && !global::TestRules.Checks.Exceeds(__value, __instance.Period.Start)");
        periodRule.Descriptor!.ComparisonName.Should().Be("Period.Start");

        RuleCallModel endRule = result.Rule(chain: 2);
        endRule.FailureCondition.Should().Be("!global::TestRules.Checks.Exceeds(__value, __instance.Start)");
        endRule.Descriptor!.Args.AsImmutableArray().Should().Equal(new RuleArgModel("Other", "\"Start\""));
        endRule.Descriptor.ComparisonName.Should().Be("Start");
    }

    [Fact]
    public void Nullable_value_type_intermediates_are_guarded()
    {
        ParserHarness.Result result = ParserHarness.Run(Prelude + """
            public record struct Window(int Size);

            public sealed record Screen(Window? Window);

            [Validator]
            public sealed partial class ScreenValidator : Validator<Screen>
            {
                static void Rules(RuleSet<Screen> r) { r.RuleFor(x => x.Window!.Value.Size).Exceeds(0); }
            }
            """);

        result.AssertNoDiagnostics();
        result.Chain().ValueExpression.Should().Be("__instance.Window.Value.Size");
        result.Chain().NullGuards.AsImmutableArray().Should().Equal("__instance.Window");
        result.Chain().Path.Should().Be("Window.Size");
    }

    [Fact]
    public void ForEach_classifies_collections()
    {
        ParserHarness.Result result = RunRules("""
            r.RuleForEach(x => x.Tags).Present();
            r.RuleForEach(x => x.Lines).SetValidator<AddressValidator>();
            r.RuleForEach(x => x.Notes).MaxChars(10);
            r.RuleForEach(x => x.Codes).Exceeds(0);
            """);

        result.AssertNoDiagnostics();
        result.Nodes.Select(n => n.Chain!.CollectionKind).Should().Equal(CollectionKind.Array, CollectionKind.List, CollectionKind.IndexedInterface, CollectionKind.Enumerable);
        result.Nodes.Select(n => n.Chain!.ElementType).Should().Equal("string", "global::Sample.Address", "string", "int");
        result.Nodes.Should().AllSatisfy(n => n.Chain!.IsForEach.Should().BeTrue());
        result.Chain(0).ValueType.Should().Be("string[]");
        result.Chain(0).Path.Should().Be("Tags");
        result.Chain(1).Rules.AsImmutableArray()[0].Child!.ValueCanBeNull.Should().BeTrue();
    }

    [Fact]
    public void Collection_rules_bind_through_covariance()
    {
        ParserHarness.Result result = RunRules("r.RuleFor(x => x.Lines).AtLeastCount(1);");

        result.AssertNoDiagnostics();
        result.Rule().FailureCondition.Should().Be("!global::TestRules.Checks.AtLeastCount(__value, 1)");
    }

    [Fact]
    public void Static_members_become_static_args()
    {
        ParserHarness.Result result = RunRules("""
            r.RuleFor(x => x.Sku).Fits(SkuPattern()).Fits(Patterns.Upper).OneOf("A", "B");
            r.RuleFor(x => x.Quantity).Exceeds(Limits.Minimum).Exceeds(Limits.Floor);
            """);

        result.AssertNoDiagnostics();
        result.Model.StaticArgs.AsImmutableArray().Should().Equal(
            new StaticArgModel("__arg0", "global::System.Text.RegularExpressions.Regex", "global::Sample.OrderValidator.SkuPattern()"),
            new StaticArgModel("__arg1", "global::System.Text.RegularExpressions.Regex", "global::Sample.Patterns.Upper"),
            new StaticArgModel("__arg2", "string[]", "new string[] { \"A\", \"B\" }"),
            new StaticArgModel("__arg3", "int", "global::Sample.Limits.Floor"));

        ImmutableArray<RuleCallModel> sku = result.Chain(0).Rules.AsImmutableArray();
        sku[0].FailureCondition.Should().Be("!global::TestRules.Checks.Fits(__value, __arg0)");
        sku[0].Descriptor!.Args.AsImmutableArray().Should().Equal(new RuleArgModel("Regex", "__arg0"));
        sku[2].FailureCondition.Should().Be("!global::TestRules.Checks.OneOf(__value, __arg2)");
        sku[2].Descriptor!.Args.AsImmutableArray().Should().Equal(new RuleArgModel("Values", "__arg2"));

        ImmutableArray<RuleCallModel> quantity = result.Chain(1).Rules.AsImmutableArray();
        quantity[0].FailureCondition.Should().Be("!global::TestRules.Checks.Exceeds(__value, 5)");
        quantity[1].FailureCondition.Should().Be("!global::TestRules.Checks.Exceeds(__value, __arg3)");
    }

    [Fact]
    public void Constants_are_formatted_as_literals()
    {
        ParserHarness.Result result = ParserHarness.Run(Prelude + """
            public enum Color : byte { Red = 1, Blue = 200 }

            public sealed record Paint(Color Color, long Amount, decimal Price, double Ratio, char Grade, string Label);

            [Validator]
            public sealed partial class PaintValidator : Validator<Paint>
            {
                static void Rules(RuleSet<Paint> r)
                {
                    r.RuleFor(x => x.Color).OneOf(Color.Blue);
                    r.RuleFor(x => x.Amount).Exceeds(-5L);
                    r.RuleFor(x => x.Price).Exceeds(1.5m);
                    r.RuleFor(x => x.Ratio).Exceeds(0.25);
                    r.RuleFor(x => x.Grade).Exceeds('a');
                    r.RuleFor(x => x.Label).MaxChars(3).WithMessage("Say \"hi\"\n");
                }
            }
            """);

        result.AssertNoDiagnostics();
        result.Model.StaticArgs.AsImmutableArray()[0].Initializer.Should().Be("new global::Sample.Color[] { ((global::Sample.Color)(((byte)(200)))) }");
        Enumerable.Range(1, 4).Select(i => result.Rule(chain: i).Descriptor!.Args.AsImmutableArray()[0].ValueExpression).Should().Equal("-5L", "1.5M", "0.25D", "'a'");
        result.Rule(chain: 5).Descriptor!.Template.Should().Be("Say \"hi\"\n");
    }

    [Fact]
    public void IsInEnum_is_a_pattern_check()
    {
        ParserHarness.Result result = ParserHarness.Run(Prelude + """
            using Iodine.Validation.TestCatalog;

            public enum Status { Draft, Live, Alias = 1 }

            [Flags]
            public enum Access { None = 0, Read = 1, Write = 2 }

            public sealed record Doc(Status Status, Status? Previous, Access Access, Access? Requested);

            [Validator]
            public sealed partial class DocValidator : Validator<Doc>
            {
                static void Rules(RuleSet<Doc> r)
                {
                    r.RuleFor(x => x.Status).IsInEnum();
                    r.RuleFor(x => x.Previous).IsInEnum();
                    r.RuleFor(x => x.Access).IsInEnum();
                    r.RuleFor(x => x.Requested).IsInEnum();
                }
            }
            """);

        result.AssertNoDiagnostics();
        result.Nodes.Select(n => n.Chain!.Rules.AsImmutableArray()[0].FailureCondition).Should().Equal(
            "!(__value is global::Sample.Status.Draft or global::Sample.Status.Live)",
            "!(__value is null or global::Sample.Status.Draft or global::Sample.Status.Live)",
            "(unchecked((ulong)__value) & 18446744073709551612UL) != 0UL",
            "__value is not null && ((unchecked((ulong)__value.Value) & 18446744073709551612UL) != 0UL)");
        result.Rule().Descriptor!.Code.Should().Be("IsInEnum");
    }

    [Fact]
    public void Modifiers_shape_descriptors_and_chains()
    {
        ParserHarness.Result result = ParserHarness.Run(Prelude + """
            public sealed record Contact([property: System.ComponentModel.DataAnnotations.Display(Name = "E-mail")] string Email, string Phone);

            [Validator(IncludeValues = true)]
            public sealed partial class ContactValidator : Validator<Contact>
            {
                static void Rules(RuleSet<Contact> r)
                {
                    r.RuleFor(x => x.Email).Cascade(Cascade.Continue).Present().WithSeverity(Severity.Warning).MaxChars(5);
                    r.RuleFor(x => x.Phone).Present().WithName("Telephone");
                }
            }
            """);

        result.AssertNoDiagnostics();
        ChainModel email = result.Chain(0);
        email.StopOnFailure.Should().BeFalse();
        email.IncludeValue.Should().BeTrue();
        email.Rules.AsImmutableArray().Select(r => r.Descriptor!.DisplayName).Should().Equal("E-mail", "E-mail");
        email.Rules.AsImmutableArray().Select(r => r.Descriptor!.Severity).Should().Equal(SeverityKind.Warning, SeverityKind.Error);
        result.Rule(chain: 1).Descriptor!.DisplayName.Should().Be("Telephone");
        result.Chain(1).StopOnFailure.Should().BeTrue();
    }

    [Fact]
    public void Children_resolve_to_instances_fields_and_constructor_parameters()
    {
        ParserHarness.Result result = ParserHarness.Run(Prelude + """
            [Validator]
            public sealed partial class AddressValidator : Validator<Address>
            {
                static void Rules(RuleSet<Address> r)
                {
                    r.RuleSet(Sets.Create, s => s.RuleFor(x => x.City).Present());
                    r.RuleSet(Sets.Create, s => s.RuleFor(x => x.City).MaxChars(3));
                    r.RuleSet(Sets.Strict, s => s.RuleFor(x => x.City).MaxChars(3));
                }
            }

            [Validator]
            public sealed partial class PeriodValidator(IServiceProvider services) : Validator<Period>
            {
                static void Rules(RuleSet<Period> r) { }

                public IServiceProvider Services => services;
            }

            [Validator]
            public sealed partial class FieldParentValidator : Validator<Order>
            {
                private readonly PeriodValidator _period;

                public FieldParentValidator(PeriodValidator period) => _period = period;

                static void Rules(RuleSet<Order> r)
                {
                    r.RuleFor(x => x.Period).SetValidator<PeriodValidator>();
                    r.RuleFor(x => x.Address).SetValidator<AddressValidator>();
                }
            }

            [Validator]
            public sealed partial class ParameterParentValidator(PeriodValidator period) : Validator<Order>
            {
                static void Rules(RuleSet<Order> r) { r.RuleFor(x => x.Period).SetValidator<PeriodValidator>(); }
            }
            """);

        result.AssertNoDiagnostics();
        result.Validator("PeriodValidator").HasInstance.Should().BeFalse();
        result.Validator("AddressValidator").HasInstance.Should().BeTrue();
        result.Validator("FieldParentValidator").HasInstance.Should().BeFalse();

        ImmutableArray<RuleNodeModel> fieldParent = result.Validator("FieldParentValidator").Nodes.AsImmutableArray();
        fieldParent[0].Chain!.Rules.AsImmutableArray()[0].Child.Should().Be(new ChildModel("global::Sample.PeriodValidator", "this._period", "global::Sample.PeriodValidator.Sets", default, true, "global::Sample.PeriodValidator"));
        fieldParent[1].Chain!.Rules.AsImmutableArray()[0].Child.Should().Be(new ChildModel("global::Sample.AddressValidator", "global::Sample.AddressValidator.Instance", "global::Sample.AddressValidator.Sets", new(["Create", "Strict"]), true, "global::Sample.AddressValidator"));
        fieldParent[1].Chain!.Rules.AsImmutableArray()[0].Kind.Should().Be(RuleCallKind.Child);

        ChildModel? parameter = result.Validator("ParameterParentValidator").Nodes.AsImmutableArray()[0].Chain!.Rules.AsImmutableArray()[0].Child;
        parameter!.Accessor.Should().Be("period");
    }

    [Fact]
    public void Include_accepts_base_types_and_interfaces()
    {
        ParserHarness.Result result = ParserHarness.Run(Prelude + """
            public interface IAuditable { string Author { get; } }

            public sealed record Article(string Author, string Title) : IAuditable;

            [Validator]
            public sealed partial class AuditableValidator : Validator<IAuditable>
            {
                static void Rules(RuleSet<IAuditable> r) { r.RuleSet(Sets.Audit, a => a.RuleFor(x => x.Author).Present()); }
            }

            [Validator]
            public sealed partial class ArticleValidator : Validator<Article>
            {
                static void Rules(RuleSet<Article> r)
                {
                    r.Include<AuditableValidator>();
                    r.RuleFor(x => x.Title).Present();
                }
            }
            """);

        result.AssertNoDiagnostics();
        RuleNodeModel include = result.Validator("ArticleValidator").Nodes.AsImmutableArray()[0];
        include.Kind.Should().Be(RuleNodeKind.Include);
        include.Include.Should().Be(new ChildModel("global::Sample.AuditableValidator", "global::Sample.AuditableValidator.Instance", "global::Sample.AuditableValidator.Sets", new(["Audit"]), false, "global::Sample.AuditableValidator"));
    }

    [Fact]
    public void Rules_from_referenced_assemblies_resolve_after_unbound_rules()
    {
        Microsoft.CodeAnalysis.MetadataReference library = ParserHarness.CompileLibrary("Shared.Rules", """
            using Iodine.Validation;

            namespace Shared;

            public static class TextRules
            {
                [Rule(Code = "Trimmed")]
                public static bool IsTrimmed(string? value) => value is null || value.Trim() == value;
            }

            public static class TextStubs
            {
                [RuleStub(typeof(TextRules), "IsTrimmed")]
                public static IRuleBuilder<T, string?> IsTrimmed<T>(this IRuleBuilder<T, string?> builder) => builder;
            }
            """).ToMetadataReference();

        ParserHarness.Result result = ParserHarness.Run(
            """
                using Iodine.Validation;
                using Shared;

                namespace Sample;

                public sealed record Order(string Sku);

                public static class LocalRules
                {
                    [Rule]
                    public static bool IsSku(string value) => value.Length == 8;
                }

                [Validator]
                public sealed partial class SkuValidator : Validator<Order>
                {
                    static void Rules(RuleSet<Order> r) { r.RuleFor(x => x.Sku).IsSku().IsTrimmed(); }
                }
                """,
            library);

        result.AssertNoDiagnostics();
        result.Chain().Rules.AsImmutableArray().Select(r => r.FailureCondition).Should().Equal("!global::Sample.LocalRules.IsSku(__value)", "!global::Shared.TextRules.IsTrimmed(__value)");
        result.Rule(rule: 1).Descriptor!.Code.Should().Be("Trimmed");
    }

    [Fact]
    public void Expression_bodied_Rules_and_block_lambdas_are_read()
    {
        ParserHarness.Result result = ParserHarness.Run(Prelude + """
            [Validator]
            public sealed partial class OrderValidator : Validator<Order>
            {
                static void Rules(RuleSet<Order> r) => r.Unless(x => x.IsGuest, g => g.RuleFor(x => x.Sku).Present());
            }
            """);

        result.AssertNoDiagnostics();
        result.Nodes.Should().ContainSingle().Which.Kind.Should().Be(RuleNodeKind.Condition);
    }

    private static ParserHarness.Result RunRules(string rules) =>
        ParserHarness.Run(Prelude + """
            public static class Numbers
            {
                public static bool IsSmall(int value) => value < 100;
            }

            public static class Patterns
            {
                public static readonly System.Text.RegularExpressions.Regex Upper = new("^[A-Z]+$");
            }

            public static class Limits
            {
                public const int Minimum = 5;

                public static int Floor { get; } = 1;
            }

            [Validator]
            public sealed partial class AddressValidator : Validator<Address> { static void Rules(RuleSet<Address> r) { } }

            [Validator]
            public sealed partial class OrderValidator : Validator<Order>
            {
                static void Rules(RuleSet<Order> r)
                {
            """ + rules + """

                }

                static bool IsGuest(Order order) => order.IsGuest;

                static bool HasLines(Order order) => order.Lines.Count > 0;

                static bool IsPositive(int value) => value > 0;

                static System.Text.RegularExpressions.Regex SkuPattern() => new("^[A-Z0-9]{8}$");
            }
            """);
}
