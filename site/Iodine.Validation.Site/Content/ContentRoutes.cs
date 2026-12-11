namespace Iodine.Validation.Site.Content;

public static class ContentRoutes
{
    public const string HomeRoute = "./";

    public static string MarkdownPath(string route) =>
        route is HomeRoute or "" ? "index.md" : route + ".md";

    public static string ResolveRepositoryPath(string url, string sourcePath)
    {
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

        return string.Join('/', segments);
    }

    public static string? RouteForRepositoryPath(string path)
    {
        switch (path)
        {
            case "README.md":
                return HomeRoute;
            case "docs/CONTEXT.md":
                return "glossary";
            case "docs/DEFERRED.md":
                return "deferred";
            case "docs/benchmarks.md":
                return "benchmarks";
            case "docs/adr/README.md":
            case "docs/adr":
                return "adr";
            case "docs/diagnostics/README.md":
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
}
