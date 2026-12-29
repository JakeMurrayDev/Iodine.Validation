namespace Iodine.Validation.Generator.Tests.Parsing;

public class KeySelectorTests
{
    private const string Prelude = """
        using System;
        using System.Collections.Generic;
        using Iodine.Validation;

        namespace Sample;

        """;

    [Fact]
    public void Unique_with_a_key_selector_is_emitted_as_a_static_lambda()
    {
        ParserHarness.Result result = Run("""
            public sealed record Line(string Sku, int Qty);
            public sealed record Order(List<Line>? Lines);

            """ + Validator("Order", "r.RuleFor(x => x.Lines).Unique(line => line.Sku);"));

        result.AssertNoDiagnostics();
        result.Rule().FailureCondition.Should().Be("!global::Iodine.Validation.CollectionRules.Unique(__value, static __key => (__key.Sku))");
        result.Rule().Descriptor!.Args.AsImmutableArray().Select(a => a.Name + "=" + a.ValueExpression).Should().Equal("KeySelector=\"line => line.Sku\"");
    }

    [Fact]
    public void Unique_key_selector_must_be_a_capture_free_lambda()
    {
        ParserHarness.Result captured = Run("""
            public sealed record Line(string Sku, int Qty);
            public sealed record Order(List<Line>? Lines, string Prefix);

            """ + Validator("Order", "r.RuleFor(x => x.Lines).Unique(line => line.Sku + r.ToString());"));
        ParserHarness.Result methodGroup = Run("""
            public sealed record Line(string Sku, int Qty);
            public sealed record Order(List<Line>? Lines);
            public static class Keys { public static readonly Func<Line, string> Sku = static l => l.Sku; }

            """ + Validator("Order", "r.RuleFor(x => x.Lines).Unique(Keys.Sku);"));

        captured.AssertSingle("IODINE0041", "r");
        methodGroup.AssertSingle("IODINE0031", "Keys.Sku");
        captured.Nodes.Should().BeEmpty();
        methodGroup.Nodes.Should().BeEmpty();
    }

    [Fact]
    public void User_rules_with_a_delegate_parameter_take_a_static_lambda()
    {
        ParserHarness.Result result = Run("""
            public static class SeqRules
            {
                [Rule(Message = "{DisplayName} has an item that fails {Predicate}.")]
                public static bool AllMatch<T>(IEnumerable<T>? value, Func<T, bool> predicate)
                {
                    if (value is null) { return true; }
                    foreach (T item in value) { if (!predicate(item)) { return false; } }
                    return true;
                }
            }

            public sealed record Scores(int[] Values);

            """ + Validator("Scores", "r.RuleFor(x => x.Values).AllMatch(v => v > 0);"));

        result.AssertNoDiagnostics();
        result.Rule().FailureCondition.Should().Be("!global::Sample.SeqRules.AllMatch(__value, static __key => (__key > 0))");
    }

    [Fact]
    public void Static_key_selectors_cannot_capture_an_injected_service()
    {
        ParserHarness.Result result = Run("""
            public sealed record Order(List<string> Lines);

            [Validator]
            public sealed partial class OrderValidator(string prefix) : Validator<Order>
            {
                void Rules(RuleSet<Order> r) => r.RuleFor(x => x.Lines).Unique(line => prefix + line);
            }
            """);

        result.AssertSingle("IODINE0031", "line => prefix + line");
    }

    private static string Validator(string model, string rules) =>
        "[Validator] public sealed partial class " + model + "Validator : Validator<" + model + "> { static void Rules(RuleSet<" + model + "> r) { " + rules + " } }\n";

    private static ParserHarness.Result Run(string declarations) => ParserHarness.Run(Prelude + declarations);
}
