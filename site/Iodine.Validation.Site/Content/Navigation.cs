namespace Iodine.Validation.Site.Content;

public sealed record NavItem(string Title, string Route);

public sealed record NavSection(string Title, IReadOnlyList<NavItem> Items);

public static class Navigation
{
    public const string RepositoryUrl = "https://github.com/JakeMurrayDev/Iodine.Validation";

    public const string SiteUrl = "https://jakemurraydev.github.io/Iodine.Validation/";

    public const string HeadlessUrl ="https://jakemurraydev.github.io/Iodine.Headless.Blazor/";

    public static IReadOnlyList<NavSection> Sections { get; } =
    [
        new("Get started",
        [
            new("Introduction", "guides/introduction"),
            new("Getting started", "guides/getting-started"),
            new("How it works", "guides/how-it-works"),
            new("Playground", "playground"),
        ]),
        new("Writing validators",
        [
            new("Rules", "guides/rules"),
            new("Built-in rules", "guides/built-in-rules"),
            new("Custom rules", "guides/custom-rules"),
            new("Conditions", "guides/conditions"),
            new("Collections and nesting", "guides/collections-and-nesting"),
            new("Rule sets and cases", "guides/rule-sets"),
            new("Messages and severity", "guides/messages-and-severity"),
            new("Async validation", "guides/async"),
        ]),
        new("Results",
        [
            new("Reading results", "guides/reading-results"),
            new("Paths", "guides/paths"),
        ]),
        new("Integrations",
        [
            new("Dependency injection", "guides/dependency-injection"),
            new("ASP.NET Core", "guides/aspnetcore"),
            new("Blazor", "guides/blazor"),
            new("gRPC", "guides/grpc"),
            new("Testing", "guides/testing"),
            new("DataAnnotations", "guides/dataannotations"),
            new("Protobuf", "guides/protobuf"),
        ]),
        new("Reference",
        [
            new("Performance guarantees", "guides/performance"),
            new("Benchmarks", "benchmarks"),
            new("Diagnostics", "diagnostics"),
            new("Design decisions", "adr"),
            new("Glossary", "glossary"),
            new("Deferred features", "deferred"),
        ]),
    ];

    public static IEnumerable<NavItem> All => Sections.SelectMany(static s => s.Items);

    public static (NavItem? Previous, NavItem? Next) Neighbours(string route)
    {
        List<NavItem> items = [.. All];
        int index = items.FindIndex(i => i.Route == route);
        if (index < 0)
        {
            return (null, null);
        }

        return (index > 0 ? items[index - 1] : null, index < items.Count - 1 ? items[index + 1] : null);
    }
}
