using System.Globalization;

namespace Iodine.Validation.Tests.Results;

public class ShapingTests
{
    private static readonly RuleDescriptor Required = TestRules.Create("Required", template: "{DisplayName} is required.");

    private static readonly RuleDescriptor Short = TestRules.Create("Short", Severity.Warning, template: "{DisplayName} is short.");

    private static readonly RuleDescriptor Max = TestRules.Create("Max", template: "At most {Max}.", args: [new RuleArg("Max", 1.5)]);

    private static ValidationResult Result(params (string Path, RuleDescriptor Rule)[] issues)
    {
        var collector = new ErrorCollector();
        foreach ((string path, RuleDescriptor rule) in issues)
        {
            collector.Add(path, rule);
        }

        return collector.ToResult();
    }

    private static ValidationResult Sample() => Result(
        ("Lines[2].Sku", Required),
        ("", Required),
        ("Name", Short),
        ("Lines[2].Sku", Max),
        ("Lines[20].Sku", Required),
        ("Lines[2]", Required),
        ("Lines[2][0]", Required),
        ("LinesTotal", Required),
        ("Settings[\"a.b\"]", Required),
        ("Lines", Required));

    private static string[] Paths(ValidationError[] errors)
    {
        var paths = new string[errors.Length];
        for (int i = 0; i < errors.Length; i++)
        {
            paths[i] = errors[i].Path;
        }

        return paths;
    }

    [Fact]
    public void ToDictionary_groups_formatted_messages_by_path_in_first_appearance_order()
    {
        Dictionary<string, string[]> dictionary = Sample().ToDictionary();

        dictionary.Keys.Should().Equal(["Lines[2].Sku", "", "Name", "Lines[20].Sku", "Lines[2]", "Lines[2][0]", "LinesTotal", "Settings[\"a.b\"]", "Lines"]);
        dictionary["Lines[2].Sku"].Should().Equal(["Name is required.", "At most 1.5."]);
        dictionary["Name"].Should().Equal(["Name is short."]);
        dictionary[""].Should().Equal(["Name is required."]);
    }

    [Fact]
    public void ToDictionary_uses_the_formatter_and_culture()
    {
        var formatter = new DictionaryMessageFormatter(new Dictionary<string, string> { ["Max_Error"] = "Höchstens {Max}." });

        Dictionary<string, string[]> dictionary = Result(("Price", Max)).ToDictionary(formatter, new CultureInfo("de-DE"));

        dictionary["Price"].Should().Equal(["Höchstens 1,5."]);
    }

    [Fact]
    public void ToDictionary_of_a_valid_result_is_empty()
    {
        default(ValidationResult).ToDictionary().Should().BeEmpty();
    }

    [Fact]
    public void ToDictionary_includes_warnings_of_a_valid_result()
    {
        ValidationResult result = Result(("Name", Short));

        result.IsValid.Should().BeTrue();
        result.ToDictionary()["Name"].Should().Equal(["Name is short."]);
    }

    [Fact]
    public void ForPath_returns_issues_at_exactly_the_path()
    {
        ValidationResult result = Sample();

        ValidationError[] sku = result.ForPath("Lines[2].Sku");
        sku.Length.Should().Be(2);
        sku[0].Rule.Should().BeSameAs(Required);
        sku[1].Rule.Should().BeSameAs(Max);

        result.ForPath("").Should().ContainSingle();
        result.ForPath("Name").Should().ContainSingle();
        result.ForPath("Name")[0].Severity.Should().Be(Severity.Warning);
        result.ForPath("Lines[2].sku").Should().BeEmpty();
        result.ForPath("Missing").Should().BeEmpty();
        default(ValidationResult).ForPath("").Should().BeEmpty();
    }

    [Fact]
    public void ForPathPrefix_returns_the_path_and_everything_below_it()
    {
        ValidationResult result = Sample();

        Paths(result.ForPathPrefix("Lines[2]")).Should().Equal(["Lines[2].Sku", "Lines[2].Sku", "Lines[2]", "Lines[2][0]"]);
        Paths(result.ForPathPrefix("Lines")).Should().Equal(["Lines[2].Sku", "Lines[2].Sku", "Lines[20].Sku", "Lines[2]", "Lines[2][0]", "Lines"]);
        Paths(result.ForPathPrefix("Settings")).Should().Equal(["Settings[\"a.b\"]"]);
        Paths(result.ForPathPrefix("Lines[2].Sku")).Should().Equal(["Lines[2].Sku", "Lines[2].Sku"]);
        result.ForPathPrefix("Line").Should().BeEmpty();
        result.ForPathPrefix("Missing").Should().BeEmpty();
    }

    [Fact]
    public void ForPathPrefix_with_an_empty_prefix_returns_everything()
    {
        ValidationResult result = Sample();

        result.ForPathPrefix("").Length.Should().Be(result.Errors.Length);
        default(ValidationResult).ForPathPrefix("").Should().BeEmpty();
    }

    [Fact]
    public void ToTree_builds_nodes_from_path_segments()
    {
        ErrorNode root = Sample().ToTree();

        root.Name.Should().Be("");
        root.Path.Should().Be("");
        root.Errors.Should().ContainSingle();
        Names(root.Children).Should().Equal(["Lines", "Name", "LinesTotal", "Settings"]);

        ErrorNode lines = root.Children[0];
        lines.Path.Should().Be("Lines");
        lines.Errors.Should().ContainSingle();
        Names(lines.Children).Should().Equal(["[2]", "[20]"]);

        ErrorNode line2 = lines.Children[0];
        line2.Path.Should().Be("Lines[2]");
        line2.Errors.Should().ContainSingle();
        Names(line2.Children).Should().Equal(["Sku", "[0]"]);

        ErrorNode sku = line2.Children[0];
        sku.Path.Should().Be("Lines[2].Sku");
        sku.Errors.Count.Should().Be(2);
        sku.Errors[1].Rule.Should().BeSameAs(Max);
        sku.Children.Should().BeEmpty();

        line2.Children[1].Path.Should().Be("Lines[2][0]");
        lines.Children[1].Children[0].Path.Should().Be("Lines[20].Sku");

        ErrorNode name = root.Children[1];
        name.Errors[0].Severity.Should().Be(Severity.Warning);

        ErrorNode settings = root.Children[3];
        settings.Errors.Should().BeEmpty();
        ErrorNode key = settings.Children.Should().ContainSingle().Which;
        key.Name.Should().Be("[\"a.b\"]");
        key.Path.Should().Be("Settings[\"a.b\"]");
        key.Errors.Should().ContainSingle();
    }

    [Fact]
    public void ToTree_handles_keys_with_brackets_and_escaped_quotes()
    {
        ErrorNode root = Result(("Settings[\"a]\\\"b\"].Value", Required), ("[3].Name", Required)).ToTree();

        Names(root.Children).Should().Equal(["Settings", "[3]"]);
        ErrorNode key = root.Children[0].Children.Should().ContainSingle().Which;
        key.Name.Should().Be("[\"a]\\\"b\"]");
        key.Children.Should().ContainSingle().Which.Name.Should().Be("Value");
        root.Children[1].Children.Should().ContainSingle().Which.Name.Should().Be("Name");
    }

    [Fact]
    public void ToTree_of_a_valid_result_is_an_empty_root()
    {
        ErrorNode root = default(ValidationResult).ToTree();

        root.Errors.Should().BeEmpty();
        root.Children.Should().BeEmpty();
    }

    private static string[] Names(IReadOnlyList<ErrorNode> nodes)
    {
        var names = new string[nodes.Count];
        for (int i = 0; i < nodes.Count; i++)
        {
            names[i] = nodes[i].Name;
        }

        return names;
    }
}
