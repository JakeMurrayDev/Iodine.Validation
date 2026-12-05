using System.Globalization;
using System.Xml.Linq;
using Microsoft.CodeAnalysis;

namespace Iodine.Validation.Policy.Tests;

/// <summary>
/// Provides documentation for metadata symbols from a compiler-generated XML documentation file.
/// </summary>
internal sealed class XmlFileDocumentationProvider : DocumentationProvider
{
    private readonly string _path;
    private readonly Dictionary<string, string> _members;

    /// <summary>
    /// Initializes a new instance of the <see cref="XmlFileDocumentationProvider"/> class.
    /// </summary>
    /// <param name="path">The path of the XML documentation file.</param>
    public XmlFileDocumentationProvider(string path)
    {
        _path = path;
        _members = XDocument.Load(path)
            .Descendants("member")
            .ToDictionary(m => m.Attribute("name")!.Value, m => m.ToString(), StringComparer.Ordinal);
    }

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is XmlFileDocumentationProvider other && other._path == _path;

    /// <inheritdoc/>
    public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(_path);

    /// <inheritdoc/>
    protected override string? GetDocumentationForSymbol(string documentationMemberID, CultureInfo preferredCulture, CancellationToken cancellationToken = default) =>
        _members.GetValueOrDefault(documentationMemberID);
}
