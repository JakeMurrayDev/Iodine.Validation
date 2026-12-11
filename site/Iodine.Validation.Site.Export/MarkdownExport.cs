using System.Text;
using Iodine.Validation.Site.Content;
using Markdig;
using Markdig.Renderers.Html;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;

namespace Iodine.Validation.Site.Export;

internal sealed class MarkdownExport
{
    private const string Summary =
        "Source-generated, NativeAOT-compatible, allocation-free-on-success validation for .NET, with a fluent authoring style. " +
        "A validator's `Rules` method is a compile-time specification: a source generator reads it and emits the checks as plain C#, " +
        "so there is no reflection and nothing is allocated on valid input. Packages: Iodine.Validation (with its generator and analyzers), " +
        "Iodine.Validation.AspNetCore, Iodine.Validation.Blazor, Iodine.Validation.Grpc and Iodine.Validation.Testing.";

    private static readonly string[] GeneratedFolders = ["guides", "adr", "diagnostics"];

    private static readonly MarkdownPipeline s_pipeline = new MarkdownPipelineBuilder()
        .UsePipeTables()
        .UseAutoIdentifiers(Markdig.Extensions.AutoIdentifiers.AutoIdentifierOptions.GitHub)
        .UseEmphasisExtras()
        .UseTaskLists()
        .UseAutoLinks()
        .UseGenericAttributes()
        .UsePreciseSourceLocation()
        .Build();

    private readonly string _root;
    private readonly List<SourcePage> _pages;
    private readonly Dictionary<string, SourcePage> _byRoute;
    private readonly List<string> _problems = [];

    private MarkdownExport(string root, List<SourcePage> pages)
    {
        _root = root;
        _pages = pages;
        _byRoute = pages.ToDictionary(static p => p.Route, StringComparer.Ordinal);
    }

    public int PageCount => _pages.Count;

    public static MarkdownExport Load(string root)
    {
        List<SourcePage> pages = [Read(root, "README.md")];
        pages.AddRange(Files(root, "site/content/guides", "*.md").Select(p => Read(root, p)));
        pages.Add(Read(root, "docs/adr/README.md"));
        pages.AddRange(Files(root, "docs/adr", "0*.md").Select(p => Read(root, p)));
        pages.Add(Read(root, "docs/diagnostics/README.md"));
        pages.AddRange(Files(root, "docs/diagnostics", "IODINE*.md").Select(p => Read(root, p)));
        pages.Add(Read(root, "docs/CONTEXT.md"));
        pages.Add(Read(root, "docs/DEFERRED.md"));
        pages.Add(Read(root, "docs/benchmarks.md"));
        return new MarkdownExport(root, pages);
    }

    public IReadOnlyList<string> WriteTo(string output)
    {
        CheckNavigation();

        Dictionary<string, string> rewritten = new(StringComparer.Ordinal);
        foreach (SourcePage page in _pages)
        {
            rewritten[page.Route] = Rewrite(page);
        }

        if (_problems.Count > 0)
        {
            return _problems;
        }

        HashSet<string> written = new(StringComparer.Ordinal);
        foreach (SourcePage page in _pages)
        {
            Write(output, ContentRoutes.MarkdownPath(page.Route), rewritten[page.Route], written);
        }

        Write(output, "llms.txt", LlmsIndex(), written);
        Write(output, "llms-full.txt", LlmsFull(rewritten), written);
        RemoveStale(output, written);
        return _problems;
    }

    private void CheckNavigation()
    {
        HashSet<string> listed = new(Navigation.All.Select(static i => i.Route), StringComparer.Ordinal);
        foreach (NavItem item in Navigation.All)
        {
            if (item.Route != "playground" && !_byRoute.ContainsKey(item.Route))
            {
                _problems.Add($"site/Iodine.Validation.Site/Content/Navigation.cs: error SITE0001: '{item.Title}' links to '{item.Route}', which has no page.");
            }
        }

        foreach (SourcePage page in _pages.Where(static p => p.Route.StartsWith("guides/", StringComparison.Ordinal)))
        {
            if (!listed.Contains(page.Route))
            {
                _problems.Add($"{page.SourcePath}: error SITE0002: the guide is missing from the side navigation (Content/Navigation.cs).");
            }
        }
    }

    private string Rewrite(SourcePage page)
    {
        List<(SourceSpan Span, string Url)> replacements = [];
        foreach (LinkInline link in page.Document.Descendants<LinkInline>())
        {
            if (link.IsImage || link.Url is null || link.UrlSpan.IsEmpty)
            {
                continue;
            }

            string? url = Resolve(link.Url, page, link.Line + 1);
            if (url is not null && url != link.Url)
            {
                replacements.Add((link.UrlSpan, url));
            }
        }

        StringBuilder text = new(page.Markdown);
        foreach ((SourceSpan span, string url) in replacements.OrderByDescending(static r => r.Span.Start))
        {
            text.Remove(span.Start, span.Length).Insert(span.Start, url);
        }

        return text.ToString();
    }

    private string? Resolve(string url, SourcePage page, int line)
    {
        if (url.Contains("://", StringComparison.Ordinal) || url.StartsWith("mailto:", StringComparison.Ordinal))
        {
            return url;
        }

        string fragment = string.Empty;
        int hash = url.IndexOf('#', StringComparison.Ordinal);
        if (hash >= 0)
        {
            fragment = url[hash..];
            url = url[..hash];
        }

        string? route;
        if (url.Length == 0)
        {
            route = page.Route;
        }
        else if (url.StartsWith('/'))
        {
            route = url.TrimStart('/');
            route = route.Length == 0 ? ContentRoutes.HomeRoute : route;
        }
        else
        {
            string path = ContentRoutes.ResolveRepositoryPath(url, page.SourcePath);
            route = ContentRoutes.RouteForRepositoryPath(path);
            if (route is null)
            {
                if (!File.Exists(Path.Combine(_root, path)) && !Directory.Exists(Path.Combine(_root, path)))
                {
                    Problem(page, line, "SITE0003", $"the link to '{url}' names {path}, which isn't in the repository.");
                }

                return Navigation.RepositoryUrl + "/blob/master/" + path + fragment;
            }
        }

        if (route == "playground")
        {
            return Navigation.SiteUrl + route + fragment;
        }

        if (!_byRoute.TryGetValue(route, out SourcePage? target))
        {
            Problem(page, line, "SITE0004", $"the link to '{url}' goes to '/{route}', which has no page.");
            return null;
        }

        if (fragment.Length > 1 && !target.HeadingIds.Contains(fragment[1..]))
        {
            Problem(page, line, "SITE0005", $"the link to '{url}{fragment}' names a heading that {target.SourcePath} doesn't have.");
        }

        return Navigation.SiteUrl + ContentRoutes.MarkdownPath(route) + fragment;
    }

    private string LlmsIndex()
    {
        StringBuilder builder = new();
        builder.AppendLine("# Iodine.Validation");
        builder.AppendLine();
        builder.AppendLine("> " + Summary);
        builder.AppendLine();
        builder.AppendLine($"Every page of this site is also plain Markdown at its address plus `.md`, such as {Navigation.SiteUrl}guides/rules.md. The site itself is a Blazor WebAssembly app, so read these files rather than the HTML pages. The whole documentation as one file: {Navigation.SiteUrl}llms-full.txt");

        foreach (NavSection section in Navigation.Sections)
        {
            builder.AppendLine();
            builder.AppendLine("## " + section.Title);
            builder.AppendLine();
            if (section == Navigation.Sections[0])
            {
                AppendEntry(builder, "Overview", _byRoute[ContentRoutes.HomeRoute]);
            }

            foreach (NavItem item in section.Items)
            {
                if (_byRoute.TryGetValue(item.Route, out SourcePage? page))
                {
                    AppendEntry(builder, item.Title, page);
                }
            }
        }

        AppendSection(builder, "Design decisions", "adr/");
        AppendSection(builder, "Diagnostics", "diagnostics/");
        return builder.ToString();
    }

    private void AppendSection(StringBuilder builder, string title, string prefix)
    {
        builder.AppendLine();
        builder.AppendLine("## " + title);
        builder.AppendLine();
        foreach (SourcePage page in _pages.Where(p => p.Route.StartsWith(prefix, StringComparison.Ordinal)))
        {
            builder.AppendLine($"- [{page.Title}]({Navigation.SiteUrl}{ContentRoutes.MarkdownPath(page.Route)})");
        }
    }

    private static void AppendEntry(StringBuilder builder, string title, SourcePage page)
    {
        builder.Append($"- [{title}]({Navigation.SiteUrl}{ContentRoutes.MarkdownPath(page.Route)})");
        builder.AppendLine(page.Lead.Length > 0 ? ": " + page.Lead : string.Empty);
    }

    private string LlmsFull(Dictionary<string, string> rewritten)
    {
        List<string> order = [ContentRoutes.HomeRoute];
        order.AddRange(Navigation.All.Select(static i => i.Route).Where(_byRoute.ContainsKey));
        order.AddRange(_pages.Select(static p => p.Route).Where(static r => r.StartsWith("adr/", StringComparison.Ordinal) || r.StartsWith("diagnostics/", StringComparison.Ordinal)));

        StringBuilder builder = new();
        builder.AppendLine("# Iodine.Validation documentation");
        builder.AppendLine();
        builder.AppendLine("> " + Summary);
        builder.AppendLine();
        builder.AppendLine($"Every page of {Navigation.SiteUrl} as Markdown: the project overview, the guides and reference pages in navigation order, then every design decision and every diagnostic. Each page starts with its address; links point to the pages' .md addresses.");
        foreach (string route in order.Distinct(StringComparer.Ordinal))
        {
            builder.AppendLine();
            builder.AppendLine("---");
            builder.AppendLine();
            builder.AppendLine("Source: " + Navigation.SiteUrl + ContentRoutes.MarkdownPath(route));
            builder.AppendLine();
            builder.AppendLine(rewritten[route].Trim());
        }

        return builder.ToString();
    }

    private void Problem(SourcePage page, int line, string code, string message) =>
        _problems.Add($"{page.SourcePath}({line}): error {code}: {message}");

    private static void Write(string output, string relative, string text, HashSet<string> written)
    {
        string path = Path.Combine(output, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        string normalized = text.ReplaceLineEndings("\n");
        if (!File.Exists(path) || File.ReadAllText(path) != normalized)
        {
            File.WriteAllText(path, normalized);
        }

        written.Add(Path.GetFullPath(path));
    }

    private static void RemoveStale(string output, HashSet<string> written)
    {
        foreach (string folder in GeneratedFolders.Select(f => Path.Combine(output, f)).Where(Directory.Exists))
        {
            foreach (string file in Directory.EnumerateFiles(folder, "*.md", SearchOption.AllDirectories))
            {
                if (!written.Contains(Path.GetFullPath(file)))
                {
                    File.Delete(file);
                }
            }
        }
    }

    private static IEnumerable<string> Files(string root, string folder, string pattern) =>
        Directory.EnumerateFiles(Path.Combine(root, folder), pattern)
            .Select(f => folder + "/" + Path.GetFileName(f))
            .Order(StringComparer.Ordinal);

    private static SourcePage Read(string root, string sourcePath)
    {
        string markdown = File.ReadAllText(Path.Combine(root, sourcePath)).ReplaceLineEndings("\n");
        string route = ContentRoutes.RouteForRepositoryPath(sourcePath)
            ?? throw new InvalidOperationException(sourcePath + " has no route on the site.");
        MarkdownDocument document = Markdown.Parse(markdown, s_pipeline);

        HeadingBlock? h1 = document.Descendants<HeadingBlock>().FirstOrDefault(static h => h.Level == 1);
        string title = h1 is null ? route : InlineText(h1.Inline);
        string lead = string.Empty;
        if (h1 is not null && document.IndexOf(h1) is int index && index + 1 < document.Count && document[index + 1] is ParagraphBlock paragraph)
        {
            lead = InlineText(paragraph.Inline);
        }

        HashSet<string> ids = new(StringComparer.Ordinal);
        foreach (HeadingBlock heading in document.Descendants<HeadingBlock>())
        {
            if (heading.GetAttributes().Id is { } id)
            {
                ids.Add(id);
            }
        }

        return new SourcePage(route, sourcePath, markdown, document, title, lead, ids);
    }

    private static string InlineText(ContainerInline? inline)
    {
        if (inline is null)
        {
            return string.Empty;
        }

        StringBuilder builder = new();
        foreach (Inline child in inline.Descendants())
        {
            switch (child)
            {
                case LiteralInline literal:
                    builder.Append(literal.Content.ToString());
                    break;
                case CodeInline code:
                    builder.Append('`').Append(code.Content).Append('`');
                    break;
                case LineBreakInline:
                    builder.Append(' ');
                    break;
            }
        }

        return builder.ToString().Trim();
    }

    private sealed record SourcePage(
        string Route,
        string SourcePath,
        string Markdown,
        MarkdownDocument Document,
        string Title,
        string Lead,
        HashSet<string> HeadingIds);
}
