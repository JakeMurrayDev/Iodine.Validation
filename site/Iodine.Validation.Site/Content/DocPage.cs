namespace Iodine.Validation.Site.Content;

public sealed record TocEntry(int Level, string Id, string Text);

public sealed record DocPage(string Route, string Title, string Lead, string Html, string PlainText, IReadOnlyList<TocEntry> Toc, string SourcePath);

public sealed record DocListing(string Route, string Key, string Title, string Summary);
