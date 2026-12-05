using System.Collections.Immutable;
using Microsoft.CodeAnalysis;

namespace Iodine.Validation.Generator;

internal static class DiagnosticFactory
{
    public static DiagnosticModel Create(DiagnosticDescriptor descriptor, Location location, params string[] args) =>
        new(
            descriptor.Id,
            location.SourceTree?.FilePath ?? "",
            location.SourceSpan,
            location.GetLineSpan().Span,
            new EquatableArray<string>(ImmutableArray.Create(args)));

    public static string Shorten(SyntaxNode node)
    {
        string text = node.ToString().Replace("\r", " ").Replace("\n", " ");
        while (text.Contains("  "))
        {
            text = text.Replace("  ", " ");
        }

        return text.Length <= 80 ? text : text.Substring(0, 77) + "...";
    }
}
