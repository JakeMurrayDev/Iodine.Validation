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

        Assert.Equal(
            ["Lines[2].Sku", "", "Name", "Lines[20].Sku", "Lines[2]", "Lines[2][0]", "LinesTotal", "Settings[\"a.b\"]", "Lines"],
            dictionary.Keys);
        Assert.Equal(["Name is required.", "At most 1.5."], dictionary["Lines[2].Sku"]);
        Assert.Equal(["Name is short."], dictionary["Name"]);
        Assert.Equal(["Name is required."], dictionary[""]);
    }

    [Fact]
    public void ToDictionary_uses_the_formatter_and_culture()
    {
        var formatter = new DictionaryMessageFormatter(new Dictionary<string, string> { ["Max_Error"] = "Höchstens {Max}." });

        Dictionary<string, string[]> dictionary = Result(("Price", Max)).ToDictionary(formatter, new CultureInfo("de-DE"));

        Assert.Equal(["Höchstens 1,5."], dictionary["Price"]);
    }

    [Fact]
    public void ToDictionary_of_a_valid_result_is_empty()
    {
        Assert.Empty(default(ValidationResult).ToDictionary());
    }

    [Fact]
    public void ToDictionary_includes_warnings_of_a_valid_result()
    {
        ValidationResult result = Result(("Name", Short));

        Assert.True(result.IsValid);
        Assert.Equal(["Name is short."], result.ToDictionary()["Name"]);
    }

    [Fact]
    public void ForPath_returns_issues_at_exactly_the_path()
    {
        ValidationResult result = Sample();

        ValidationError[] sku = result.ForPath("Lines[2].Sku");
        Assert.Equal(2, sku.Length);
        Assert.Same(Required, sku[0].Rule);
        Assert.Same(Max, sku[1].Rule);

        Assert.Single(result.ForPath(""));
        Assert.Single(result.ForPath("Name"));
        Assert.Equal(Severity.Warning, result.ForPath("Name")[0].Severity);
        Assert.Empty(result.ForPath("Lines[2].sku"));
        Assert.Empty(result.ForPath("Missing"));
        Assert.Empty(default(ValidationResult).ForPath(""));
    }

    [Fact]
    public void ForPathPrefix_returns_the_path_and_everything_below_it()
    {
        ValidationResult result = Sample();

        Assert.Equal(["Lines[2].Sku", "Lines[2].Sku", "Lines[2]", "Lines[2][0]"], Paths(result.ForPathPrefix("Lines[2]")));
        Assert.Equal(
            ["Lines[2].Sku", "Lines[2].Sku", "Lines[20].Sku", "Lines[2]", "Lines[2][0]", "Lines"],
            Paths(result.ForPathPrefix("Lines")));
        Assert.Equal(["Settings[\"a.b\"]"], Paths(result.ForPathPrefix("Settings")));
        Assert.Equal(["Lines[2].Sku", "Lines[2].Sku"], Paths(result.ForPathPrefix("Lines[2].Sku")));
        Assert.Empty(result.ForPathPrefix("Line"));
        Assert.Empty(result.ForPathPrefix("Missing"));
    }

    [Fact]
    public void ForPathPrefix_with_an_empty_prefix_returns_everything()
    {
        ValidationResult result = Sample();

        Assert.Equal(result.Errors.Length, result.ForPathPrefix("").Length);
        Assert.Empty(default(ValidationResult).ForPathPrefix(""));
    }

    [Fact]
    public void ToTree_builds_nodes_from_path_segments()
    {
        ErrorNode root = Sample().ToTree();

        Assert.Equal("", root.Name);
        Assert.Equal("", root.Path);
        Assert.Single(root.Errors);
        Assert.Equal(["Lines", "Name", "LinesTotal", "Settings"], Names(root.Children));

        ErrorNode lines = root.Children[0];
        Assert.Equal("Lines", lines.Path);
        Assert.Single(lines.Errors);
        Assert.Equal(["[2]", "[20]"], Names(lines.Children));

        ErrorNode line2 = lines.Children[0];
        Assert.Equal("Lines[2]", line2.Path);
        Assert.Single(line2.Errors);
        Assert.Equal(["Sku", "[0]"], Names(line2.Children));

        ErrorNode sku = line2.Children[0];
        Assert.Equal("Lines[2].Sku", sku.Path);
        Assert.Equal(2, sku.Errors.Count);
        Assert.Same(Max, sku.Errors[1].Rule);
        Assert.Empty(sku.Children);

        Assert.Equal("Lines[2][0]", line2.Children[1].Path);
        Assert.Equal("Lines[20].Sku", lines.Children[1].Children[0].Path);

        ErrorNode name = root.Children[1];
        Assert.Equal(Severity.Warning, name.Errors[0].Severity);

        ErrorNode settings = root.Children[3];
        Assert.Empty(settings.Errors);
        ErrorNode key = Assert.Single(settings.Children);
        Assert.Equal("[\"a.b\"]", key.Name);
        Assert.Equal("Settings[\"a.b\"]", key.Path);
        Assert.Single(key.Errors);
    }

    [Fact]
    public void ToTree_handles_keys_with_brackets_and_escaped_quotes()
    {
        ErrorNode root = Result(("Settings[\"a]\\\"b\"].Value", Required), ("[3].Name", Required)).ToTree();

        Assert.Equal(["Settings", "[3]"], Names(root.Children));
        ErrorNode key = Assert.Single(root.Children[0].Children);
        Assert.Equal("[\"a]\\\"b\"]", key.Name);
        Assert.Equal("Value", Assert.Single(key.Children).Name);
        Assert.Equal("Name", Assert.Single(root.Children[1].Children).Name);
    }

    [Fact]
    public void ToTree_of_a_valid_result_is_an_empty_root()
    {
        ErrorNode root = default(ValidationResult).ToTree();

        Assert.Empty(root.Errors);
        Assert.Empty(root.Children);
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
