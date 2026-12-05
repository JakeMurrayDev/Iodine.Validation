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
        ParserHarness.Result result = RunRules("r.RuleFor(x => x.Sku).When(x => x.IsCompany).Unless(IsGuest).NotEmpty();");

        result.AssertNoDiagnostics();
        Assert.Equal("(__instance.IsCompany) && !IsGuest(__instance)", result.Chain().Condition);
    }

    [Fact]
    public void Condition_blocks_nest()
    {
        ParserHarness.Result result = RunRules("""
            r.When(x => x.IsCompany, c =>
            {
                c.RuleFor(x => x.Sku).NotEmpty();
                c.Unless(x => x.IsGuest, g => g.RuleFor(x => x.Sku).MaximumLength(8));
            });
            """);

        result.AssertNoDiagnostics();
        RuleNodeModel when = Assert.Single(result.Nodes);
        Assert.Equal(RuleNodeKind.Condition, when.Kind);
        Assert.Equal("(__instance.IsCompany)", when.Condition);
        ImmutableArray<RuleNodeModel> children = when.Children.AsImmutableArray();
        Assert.Equal(RuleNodeKind.Chain, children[0].Kind);
        Assert.Equal(RuleNodeKind.Condition, children[1].Kind);
        Assert.Equal("!(__instance.IsGuest)", children[1].Condition);
        Assert.Equal(RuleNodeKind.Chain, Assert.Single(children[1].Children.AsImmutableArray()).Kind);
    }

    [Fact]
    public void Rule_sets_keep_their_position_and_collect_names()
    {
        ParserHarness.Result result = RunRules("""
            r.RuleSet(Sets.Create, s => s.RuleFor(x => x.Sku).NotEmpty());
            r.RuleFor(x => x.Sku).MaximumLength(8);
            r.RuleSet(Sets.Update, s => { s.RuleSet(Sets.Create, c => c.RuleFor(x => x.Sku).NotEmpty()); });
            r.RuleSet(Sets.Default, s => s.RuleFor(x => x.Sku).NotEmpty());
            """);

        result.AssertNoDiagnostics();
        Assert.Equal(["Create", "Update"], result.Model.SetNames.AsImmutableArray());
        Assert.Equal(
            [RuleNodeKind.RuleSet, RuleNodeKind.Chain, RuleNodeKind.RuleSet, RuleNodeKind.RuleSet],
            result.Nodes.Select(n => n.Kind));
        Assert.Equal(["Create", null, "Update", "Default"], result.Nodes.Select(n => n.SetName));
        Assert.Equal("Create", result.Nodes[2].Children.AsImmutableArray()[0].SetName);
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
        Assert.Equal("!(__instance.Start < __instance.End)", range.FailureCondition);
        Assert.True(range.EvenIfPropertiesInvalid);
        Assert.Equal(
            new DescriptorModel("Range", "Order", "", "Start must precede end.", SeverityKind.Error, new(["Order_Range_Error", "Range_Error"]), default, null),
            range.Descriptor);

        ObjectRuleModel lines = result.Nodes[1].ObjectRule!;
        Assert.Equal("!HasLines(__instance)", lines.FailureCondition);
        Assert.False(lines.EvenIfPropertiesInvalid);
        Assert.Equal(SeverityKind.Info, lines.Descriptor.Severity);
        Assert.Equal("Must", lines.Descriptor.Code);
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
        Assert.Equal(
            [
                "!(__value % 2 == 0)",
                "!(__value >= __instance.Minimum)",
                "!IsPositive(__value)",
                "!global::Sample.Numbers.IsSmall(__value)",
                "!(Math.Abs(__value) < 1000)",
            ],
            result.Chain().Rules.AsImmutableArray().Select(r => r.FailureCondition));
    }

    [Fact]
    public void Lambda_rewriting_keeps_member_names_and_nested_lambdas()
    {
        ParserHarness.Result result = RunRules("r.RuleFor(x => x.Tags).Must((x, Tags) => Tags.Length > x.Quantity && Array.TrueForAll(Tags, Tags => Tags.Length > 0));");

        result.AssertNoDiagnostics();
        Assert.Equal(
            "!(__value.Length > __instance.Quantity && Array.TrueForAll(__value, Tags => Tags.Length > 0))",
            result.Rule().FailureCondition);
    }

    [Fact]
    public void Selectors_null_guard_intermediates_and_skip_nullable_value()
    {
        ParserHarness.Result result = RunRules("""
            r.RuleFor(x => x.Address!.City).NotEmpty();
            r.RuleFor(x => x.Period!.End).GreaterThan(x => x.Period!.Start);
            r.RuleFor(x => x.End).GreaterThan(x => x.Start);
            """);

        result.AssertNoDiagnostics();
        ChainModel city = result.Chain(0);
        Assert.Equal("__instance.Address.City", city.ValueExpression);
        Assert.Equal(["__instance.Address"], city.NullGuards.AsImmutableArray());
        Assert.Equal("Address.City", city.Path);
        Assert.Equal("City", city.Rules.AsImmutableArray()[0].Descriptor!.DisplayName);
        Assert.Equal("Address.City", city.Rules.AsImmutableArray()[0].Descriptor!.PropertyName);
        Assert.Equal("Order_Address_City_NotEmpty_Error", city.Rules.AsImmutableArray()[0].Descriptor!.LocalizationKeys.AsImmutableArray()[0]);

        RuleCallModel periodRule = result.Rule(chain: 1);
        Assert.Equal(
            "__instance.Period is not null && !global::TestRules.Checks.GreaterThan(__value, __instance.Period.Start)",
            periodRule.FailureCondition);
        Assert.Equal("Period.Start", periodRule.Descriptor!.ComparisonName);

        RuleCallModel endRule = result.Rule(chain: 2);
        Assert.Equal("!global::TestRules.Checks.GreaterThan(__value, __instance.Start)", endRule.FailureCondition);
        Assert.Equal([new RuleArgModel("Other", "\"Start\"")], endRule.Descriptor!.Args.AsImmutableArray());
        Assert.Equal("Start", endRule.Descriptor.ComparisonName);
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
                static void Rules(RuleSet<Screen> r) { r.RuleFor(x => x.Window!.Value.Size).GreaterThan(0); }
            }
            """);

        result.AssertNoDiagnostics();
        Assert.Equal("__instance.Window.Value.Size", result.Chain().ValueExpression);
        Assert.Equal(["__instance.Window"], result.Chain().NullGuards.AsImmutableArray());
        Assert.Equal("Window.Size", result.Chain().Path);
    }

    [Fact]
    public void ForEach_classifies_collections()
    {
        ParserHarness.Result result = RunRules("""
            r.RuleForEach(x => x.Tags).NotEmpty();
            r.RuleForEach(x => x.Lines).SetValidator<AddressValidator>();
            r.RuleForEach(x => x.Notes).MaximumLength(10);
            r.RuleForEach(x => x.Codes).GreaterThan(0);
            """);

        result.AssertNoDiagnostics();
        Assert.Equal(
            [CollectionKind.Array, CollectionKind.List, CollectionKind.IndexedInterface, CollectionKind.Enumerable],
            result.Nodes.Select(n => n.Chain!.CollectionKind));
        Assert.Equal(
            ["string", "global::Sample.Address", "string", "int"],
            result.Nodes.Select(n => n.Chain!.ElementType));
        Assert.All(result.Nodes, n => Assert.True(n.Chain!.IsForEach));
        Assert.Equal("string[]", result.Chain(0).ValueType);
        Assert.Equal("Tags", result.Chain(0).Path);
        Assert.True(result.Chain(1).Rules.AsImmutableArray()[0].Child!.ValueCanBeNull);
    }

    [Fact]
    public void Collection_rules_bind_through_covariance()
    {
        ParserHarness.Result result = RunRules("r.RuleFor(x => x.Lines).MinCount(1);");

        result.AssertNoDiagnostics();
        Assert.Equal("!global::TestRules.Checks.MinCount(__value, 1)", result.Rule().FailureCondition);
    }

    [Fact]
    public void Static_members_become_static_args()
    {
        ParserHarness.Result result = RunRules("""
            r.RuleFor(x => x.Sku).Matches(SkuPattern()).Matches(Patterns.Upper).In("A", "B");
            r.RuleFor(x => x.Quantity).GreaterThan(Limits.Minimum).GreaterThan(Limits.Floor);
            """);

        result.AssertNoDiagnostics();
        Assert.Equal(
            [
                new StaticArgModel("__arg0", "global::System.Text.RegularExpressions.Regex", "global::Sample.OrderValidator.SkuPattern()"),
                new StaticArgModel("__arg1", "global::System.Text.RegularExpressions.Regex", "global::Sample.Patterns.Upper"),
                new StaticArgModel("__arg2", "string[]", "new string[] { \"A\", \"B\" }"),
                new StaticArgModel("__arg3", "int", "global::Sample.Limits.Floor"),
            ],
            result.Model.StaticArgs.AsImmutableArray());

        ImmutableArray<RuleCallModel> sku = result.Chain(0).Rules.AsImmutableArray();
        Assert.Equal("!global::TestRules.Checks.Matches(__value, __arg0)", sku[0].FailureCondition);
        Assert.Equal([new RuleArgModel("Regex", "__arg0")], sku[0].Descriptor!.Args.AsImmutableArray());
        Assert.Equal("!global::TestRules.Checks.In(__value, __arg2)", sku[2].FailureCondition);
        Assert.Equal([new RuleArgModel("Values", "__arg2")], sku[2].Descriptor!.Args.AsImmutableArray());

        ImmutableArray<RuleCallModel> quantity = result.Chain(1).Rules.AsImmutableArray();
        Assert.Equal("!global::TestRules.Checks.GreaterThan(__value, 5)", quantity[0].FailureCondition);
        Assert.Equal("!global::TestRules.Checks.GreaterThan(__value, __arg3)", quantity[1].FailureCondition);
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
                    r.RuleFor(x => x.Color).In(Color.Blue);
                    r.RuleFor(x => x.Amount).GreaterThan(-5L);
                    r.RuleFor(x => x.Price).GreaterThan(1.5m);
                    r.RuleFor(x => x.Ratio).GreaterThan(0.25);
                    r.RuleFor(x => x.Grade).GreaterThan('a');
                    r.RuleFor(x => x.Label).MaximumLength(3).WithMessage("Say \"hi\"\n");
                }
            }
            """);

        result.AssertNoDiagnostics();
        Assert.Equal("new global::Sample.Color[] { ((global::Sample.Color)(((byte)(200)))) }", result.Model.StaticArgs.AsImmutableArray()[0].Initializer);
        Assert.Equal(
            ["-5L", "1.5M", "0.25D", "'a'"],
            Enumerable.Range(1, 4).Select(i => result.Rule(chain: i).Descriptor!.Args.AsImmutableArray()[0].ValueExpression));
        Assert.Equal("Say \"hi\"\n", result.Rule(chain: 5).Descriptor!.Template);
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
        Assert.Equal(
            [
                "!(__value is global::Sample.Status.Draft or global::Sample.Status.Live)",
                "!(__value is null or global::Sample.Status.Draft or global::Sample.Status.Live)",
                "(unchecked((ulong)__value) & 18446744073709551612UL) != 0UL",
                "__value is not null && (unchecked((ulong)__value.Value) & 18446744073709551612UL) != 0UL",
            ],
            result.Nodes.Select(n => n.Chain!.Rules.AsImmutableArray()[0].FailureCondition));
        Assert.Equal("IsInEnum", result.Rule().Descriptor!.Code);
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
                    r.RuleFor(x => x.Email).Cascade(Cascade.Continue).NotEmpty().WithSeverity(Severity.Warning).MaximumLength(5);
                    r.RuleFor(x => x.Phone).NotEmpty().WithName("Telephone");
                }
            }
            """);

        result.AssertNoDiagnostics();
        ChainModel email = result.Chain(0);
        Assert.False(email.StopOnFailure);
        Assert.True(email.IncludeValue);
        Assert.Equal(["E-mail", "E-mail"], email.Rules.AsImmutableArray().Select(r => r.Descriptor!.DisplayName));
        Assert.Equal([SeverityKind.Warning, SeverityKind.Error], email.Rules.AsImmutableArray().Select(r => r.Descriptor!.Severity));
        Assert.Equal("Telephone", result.Rule(chain: 1).Descriptor!.DisplayName);
        Assert.True(result.Chain(1).StopOnFailure);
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
                    r.RuleSet(Sets.Create, s => s.RuleFor(x => x.City).NotEmpty());
                    r.RuleSet(Sets.Create, s => s.RuleFor(x => x.City).MaximumLength(3));
                    r.RuleSet(Sets.Strict, s => s.RuleFor(x => x.City).MaximumLength(3));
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
        Assert.False(result.Validator("PeriodValidator").HasInstance);
        Assert.True(result.Validator("AddressValidator").HasInstance);
        Assert.False(result.Validator("FieldParentValidator").HasInstance);

        ImmutableArray<RuleNodeModel> fieldParent = result.Validator("FieldParentValidator").Nodes.AsImmutableArray();
        Assert.Equal(
            new ChildModel("global::Sample.PeriodValidator", "this._period", "global::Sample.PeriodValidator.Sets", default, true),
            fieldParent[0].Chain!.Rules.AsImmutableArray()[0].Child);
        Assert.Equal(
            new ChildModel("global::Sample.AddressValidator", "global::Sample.AddressValidator.Instance", "global::Sample.AddressValidator.Sets", new(["Create", "Strict"]), true),
            fieldParent[1].Chain!.Rules.AsImmutableArray()[0].Child);
        Assert.Equal(RuleCallKind.Child, fieldParent[1].Chain!.Rules.AsImmutableArray()[0].Kind);

        ChildModel? parameter = result.Validator("ParameterParentValidator").Nodes.AsImmutableArray()[0].Chain!.Rules.AsImmutableArray()[0].Child;
        Assert.Equal("period", parameter!.Accessor);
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
                static void Rules(RuleSet<IAuditable> r) { r.RuleSet(Sets.Audit, a => a.RuleFor(x => x.Author).NotEmpty()); }
            }

            [Validator]
            public sealed partial class ArticleValidator : Validator<Article>
            {
                static void Rules(RuleSet<Article> r)
                {
                    r.Include<AuditableValidator>();
                    r.RuleFor(x => x.Title).NotEmpty();
                }
            }
            """);

        result.AssertNoDiagnostics();
        RuleNodeModel include = result.Validator("ArticleValidator").Nodes.AsImmutableArray()[0];
        Assert.Equal(RuleNodeKind.Include, include.Kind);
        Assert.Equal(
            new ChildModel("global::Sample.AuditableValidator", "global::Sample.AuditableValidator.Instance", "global::Sample.AuditableValidator.Sets", new(["Audit"]), false),
            include.Include);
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
        Assert.Equal(
            ["!global::Sample.LocalRules.IsSku(__value)", "!global::Shared.TextRules.IsTrimmed(__value)"],
            result.Chain().Rules.AsImmutableArray().Select(r => r.FailureCondition));
        Assert.Equal("Trimmed", result.Rule(rule: 1).Descriptor!.Code);
    }

    [Fact]
    public void Expression_bodied_Rules_and_block_lambdas_are_read()
    {
        ParserHarness.Result result = ParserHarness.Run(Prelude + """
            [Validator]
            public sealed partial class OrderValidator : Validator<Order>
            {
                static void Rules(RuleSet<Order> r) => r.Unless(x => x.IsGuest, g => g.RuleFor(x => x.Sku).NotEmpty());
            }
            """);

        result.AssertNoDiagnostics();
        Assert.Equal(RuleNodeKind.Condition, Assert.Single(result.Nodes).Kind);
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
