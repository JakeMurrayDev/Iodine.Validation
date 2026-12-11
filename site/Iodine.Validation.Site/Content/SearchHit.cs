namespace Iodine.Validation.Site.Content;

public sealed record SearchHit(string Route, string Kind, string Title, string Snippet, int Score)
{
    public static List<SearchHit> Find(IReadOnlyList<DocPage> pages, string query)
    {
        string[] terms = query.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (terms.Length == 0)
        {
            return [.. pages
                .Where(static p => p.Route.StartsWith("guides/", StringComparison.Ordinal))
                .Take(8)
                .Select(static p => new SearchHit(p.Route, KindOf(p.Route), p.Title, Trim(p.Lead, 0), 0))];
        }

        List<SearchHit> hits = [];
        foreach (DocPage page in pages)
        {
            int score = 0;
            int firstMatch = -1;
            bool all = true;
            foreach (string term in terms)
            {
                int inTitle = page.Title.IndexOf(term, StringComparison.OrdinalIgnoreCase);
                int inToc = page.Toc.Any(t => t.Text.Contains(term, StringComparison.OrdinalIgnoreCase)) ? 1 : -1;
                int inText = page.PlainText.IndexOf(term, StringComparison.OrdinalIgnoreCase);
                if (inTitle < 0 && inToc < 0 && inText < 0)
                {
                    all = false;
                    break;
                }

                score += (inTitle >= 0 ? (inTitle == 0 ? 60 : 40) : 0) + (inToc >= 0 ? 15 : 0) + (inText >= 0 ? 5 : 0);
                if (firstMatch < 0 && inText >= 0)
                {
                    firstMatch = inText;
                }
            }

            if (all)
            {
                if (page.Route.StartsWith("guides/", StringComparison.Ordinal))
                {
                    score += 10;
                }

                hits.Add(new SearchHit(page.Route, KindOf(page.Route), page.Title, firstMatch >= 0 ? Trim(page.PlainText, firstMatch) : Trim(page.Lead, 0), score));
            }
        }

        hits.Sort(static (a, b) => b.Score.CompareTo(a.Score));
        return hits.Count > 12 ? hits[..12] : hits;
    }

    private static string KindOf(string route) => (route.IndexOf('/', StringComparison.Ordinal) is var i and > 0 ? route[..i] : route) switch
    {
        "guides" => "Guide",
        "adr" => "Decision",
        "diagnostics" => "Diagnostic",
        _ => "Reference",
    };

    private static string Trim(string text, int around)
    {
        int start = Math.Max(0, around - 40);
        int length = Math.Min(140, text.Length - start);
        string snippet = text.Substring(start, length).Trim();
        return (start > 0 ? "…" : string.Empty) + snippet + (start + length < text.Length ? "…" : string.Empty);
    }
}
