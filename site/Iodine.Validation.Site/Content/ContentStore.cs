using System.Net;

namespace Iodine.Validation.Site.Content;

public sealed class ContentStore(HttpClient http)
{
    private readonly Dictionary<string, Task<DocPage?>> _pages = [];
    private Task<IReadOnlyList<DocListing>>? _adrs;
    private Task<IReadOnlyList<DocListing>>? _diagnostics;
    private Task<IReadOnlyList<DocPage>>? _searchIndex;

    public Task<DocPage?> GetGuideAsync(string slug) =>
        LoadAsync("guides/" + slug, "content/guides/" + slug + ".md", "site/content/guides/" + slug + ".md");

    public Task<DocPage?> GetAdrAsync(string slug) =>
        LoadAsync("adr/" + slug, "content/adr/" + slug + ".md", "docs/adr/" + slug + ".md");

    public Task<DocPage?> GetDiagnosticAsync(string id) =>
        LoadAsync("diagnostics/" + id, "content/diagnostics/" + id + ".md", "docs/diagnostics/" + id + ".md");

    public Task<DocPage?> GetRepositoryDocAsync(string route, string fileName) =>
        LoadAsync(route, "content/docs/" + fileName, "docs/" + fileName);

    public Task<IReadOnlyList<DocListing>> GetAdrsAsync() => _adrs ??= ListAsync("adr", GetAdrAsync);

    public Task<IReadOnlyList<DocListing>> GetDiagnosticsAsync() => _diagnostics ??= ListAsync("diagnostics", GetDiagnosticAsync);

    public Task<IReadOnlyList<DocPage>> GetSearchIndexAsync() => _searchIndex ??= BuildSearchIndexAsync();

    private Task<DocPage?> LoadAsync(string route, string url, string sourcePath)
    {
        if (!_pages.TryGetValue(route, out Task<DocPage?>? page))
        {
            page = FetchAsync(route, url, sourcePath);
            _pages[route] = page;
        }

        return page;
    }

    private async Task<DocPage?> FetchAsync(string route, string url, string sourcePath)
    {
        using HttpResponseMessage response = await http.GetAsync(url);
        if (response.StatusCode == HttpStatusCode.NotFound || !response.IsSuccessStatusCode)
        {
            return null;
        }

        string markdown = await response.Content.ReadAsStringAsync();
        if (markdown.TrimStart().StartsWith("<!DOCTYPE", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return MarkdownRenderer.Render(route, sourcePath, markdown);
    }

    private async Task<IReadOnlyList<DocListing>> ListAsync(string folder, Func<string, Task<DocPage?>> load)
    {
        string index = await http.GetStringAsync("content/" + folder + "/index.txt");
        string[] keys = index.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        DocPage?[] pages = await Task.WhenAll(keys.Select(load));
        List<DocListing> listings = [];
        for (int i = 0; i < keys.Length; i++)
        {
            if (pages[i] is { } page)
            {
                listings.Add(new DocListing(page.Route, keys[i], page.Title, page.Lead));
            }
        }

        listings.Sort(static (a, b) => string.CompareOrdinal(a.Key, b.Key));
        return listings;
    }

    private async Task<IReadOnlyList<DocPage>> BuildSearchIndexAsync()
    {
        Task<DocPage?>[] guides =
        [
            .. Navigation.All
                .Where(static i => i.Route.StartsWith("guides/", StringComparison.Ordinal))
                .Select(i => GetGuideAsync(i.Route["guides/".Length..])),
            GetRepositoryDocAsync("glossary", "CONTEXT.md"),
            GetRepositoryDocAsync("deferred", "DEFERRED.md"),
            GetRepositoryDocAsync("benchmarks", "benchmarks.md"),
        ];
        DocPage?[] loaded = await Task.WhenAll(guides);
        await Task.WhenAll(GetAdrsAsync(), GetDiagnosticsAsync());

        List<DocPage> all = [.. loaded.OfType<DocPage>()];
        foreach (DocListing listing in (await GetAdrsAsync()).Concat(await GetDiagnosticsAsync()))
        {
            if (_pages.TryGetValue(listing.Route, out Task<DocPage?>? page) && await page is { } doc)
            {
                all.Add(doc);
            }
        }

        return all;
    }
}
