using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using Markdig;
using Markdig.Extensions.Tables;
using Markdig.Renderers;
using Markdig.Renderers.Html;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;

namespace Iodine.Validation.Site.Content;

public static partial class MarkdownRenderer
{
    private static readonly MarkdownPipeline s_pipeline = new MarkdownPipelineBuilder()
        .UsePipeTables()
        .UseAutoIdentifiers(Markdig.Extensions.AutoIdentifiers.AutoIdentifierOptions.GitHub)
        .UseEmphasisExtras()
        .UseTaskLists()
        .UseAutoLinks()
        .UseGenericAttributes()
        .Build();

    public static DocPage Render(string route, string sourcePath, string markdown)
    {
        MarkdownDocument document = Markdown.Parse(markdown, s_pipeline);

        string title = route;
        HeadingBlock? h1 = document.Descendants<HeadingBlock>().FirstOrDefault(static h => h.Level == 1);
        if (h1 is not null)
        {
            title = InlineText(h1.Inline);
            document.Remove(h1);
        }

        string lead = string.Empty;
        if (document.FirstOrDefault() is ParagraphBlock first)
        {
            lead = InlineText(first.Inline);
        }

        List<TocEntry> toc = [];
        foreach (HeadingBlock heading in document.Descendants<HeadingBlock>())
        {
            string? id = heading.GetAttributes().Id;
            if (heading.Level is 2 or 3 && id is not null)
            {
                toc.Add(new TocEntry(heading.Level, id, InlineText(heading.Inline)));
            }
        }

        foreach (LinkInline link in document.Descendants<LinkInline>())
        {
            if (link.Url is { } url && !link.IsImage)
            {
                link.Url = RewriteLink(url, sourcePath, route);
                if (link.Url.StartsWith("http", StringComparison.Ordinal))
                {
                    link.GetAttributes().AddPropertyIfNotExist("rel", "noopener");
                }
            }
        }

        foreach (Table table in document.Descendants<Table>().ToList())
        {
            table.GetAttributes().AddClass("doc-table");
        }

        using StringWriter writer = new();
        HtmlRenderer renderer = new(writer);
        s_pipeline.Setup(renderer);
        renderer.ObjectRenderers.ReplaceOrAdd<CodeBlockRenderer>(new SiteCodeBlockRenderer());
        renderer.Render(document);
        writer.Flush();

        string html = TableWrap().Replace(writer.ToString(), "<div class=\"table-wrap\"><table$1</table></div>");
        return new DocPage(route, title, lead, html, PlainText(document), toc, sourcePath);
    }

    public static string RewriteLink(string url, string sourcePath, string currentRoute)
    {
        if (url.StartsWith('#'))
        {
            return currentRoute + url;
        }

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

        if (url.StartsWith('/'))
        {
            return url.TrimStart('/') + fragment;
        }

        string directory = sourcePath.Contains('/', StringComparison.Ordinal) ? sourcePath[..sourcePath.LastIndexOf('/')] : string.Empty;
        List<string> segments = [.. directory.Split('/', StringSplitOptions.RemoveEmptyEntries)];
        foreach (string part in url.Split('/'))
        {
            if (part == "..")
            {
                if (segments.Count > 0)
                {
                    segments.RemoveAt(segments.Count - 1);
                }
            }
            else if (part.Length > 0 && part != ".")
            {
                segments.Add(part);
            }
        }

        string path = string.Join('/', segments);
        string? route = RouteForRepositoryPath(path);
        return route is null
            ? Navigation.RepositoryUrl + "/blob/master/" + path + fragment
            : route + fragment;
    }

    public static string? RouteForRepositoryPath(string path)
    {
        switch (path)
        {
            case "README.md":
                return "./";
            case "docs/CONTEXT.md":
                return "glossary";
            case "docs/DEFERRED.md":
                return "deferred";
            case "docs/benchmarks.md":
                return "benchmarks";
            case "docs/adr/README.md":
            case "docs/adr":
                return "adr";
            case "docs/diagnostics":
                return "diagnostics";
        }

        if (!path.EndsWith(".md", StringComparison.Ordinal))
        {
            return null;
        }

        string name = path[(path.LastIndexOf('/') + 1)..^3];
        if (path.StartsWith("docs/adr/", StringComparison.Ordinal))
        {
            return "adr/" + name;
        }

        if (path.StartsWith("docs/diagnostics/", StringComparison.Ordinal))
        {
            return "diagnostics/" + name;
        }

        if (path.StartsWith("site/content/guides/", StringComparison.Ordinal))
        {
            return "guides/" + name;
        }

        return null;
    }

    private static string InlineText(ContainerInline? inline)
    {
        if (inline is null)
        {
            return string.Empty;
        }

        StringBuilder builder = new();
        foreach (Inline child in inline.Descendants<Inline>())
        {
            switch (child)
            {
                case LiteralInline literal:
                    builder.Append(literal.Content.ToString());
                    break;
                case CodeInline code:
                    builder.Append(code.Content);
                    break;
                case LineBreakInline:
                    builder.Append(' ');
                    break;
            }
        }

        return builder.ToString();
    }

    private static string PlainText(MarkdownDocument document)
    {
        StringBuilder builder = new();
        foreach (Block block in document.Descendants<Block>())
        {
            switch (block)
            {
                case HeadingBlock heading:
                    builder.Append(InlineText(heading.Inline)).Append(". ");
                    break;
                case ParagraphBlock paragraph:
                    builder.Append(InlineText(paragraph.Inline)).Append(' ');
                    break;
            }
        }

        return WhiteSpace().Replace(builder.ToString(), " ");
    }

    [GeneratedRegex("<table(.*?)</table>", RegexOptions.Singleline)]
    private static partial Regex TableWrap();

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhiteSpace();

    private sealed partial class SiteCodeBlockRenderer : HtmlObjectRenderer<CodeBlock>
    {
        protected override void Write(HtmlRenderer renderer, CodeBlock obj)
        {
            string? language = null;
            string? title = null;
            if (obj is FencedCodeBlock fenced)
            {
                language = fenced.Info;
                Match match = TitleArgument().Match(fenced.Arguments ?? string.Empty);
                if (match.Success)
                {
                    title = match.Groups[1].Value;
                }
            }

            renderer.Write(CodeFigure.Render(language, title, obj.Lines.ToString()));
        }

        [GeneratedRegex("title=\"([^\"]*)\"")]
        private static partial Regex TitleArgument();
    }
}

public static class CodeFigure
{
    public static string Render(string? language, string? title, string code)
    {
        string caption = string.IsNullOrEmpty(title) ? string.Empty : "<figcaption>" + WebUtility.HtmlEncode(title) + "</figcaption>";
        string lang = string.IsNullOrEmpty(language) ? "text" : WebUtility.HtmlEncode(language);
        return "<figure class=\"code-block\">" + caption
            + "<button type=\"button\" class=\"copy-button\" data-copy aria-label=\"Copy code\">Copy</button>"
            + "<pre><code class=\"language-" + lang + "\">" + Highlighter.Highlight(code, language) + "</code></pre></figure>\n";
    }
}
