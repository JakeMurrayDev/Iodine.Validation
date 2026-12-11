using System.Text.RegularExpressions;
using System.Xml.Linq;
using Microsoft.CodeAnalysis;

namespace Iodine.Validation.Policy.Tests;

public class XmlDocConventionTests
{
    [Fact]
    public void Public_api_follows_Microsoft_documentation_conventions()
    {
        var violations = new Violations();

        foreach (ISymbol member in ShippedApi.VisibleMembers)
        {
            string? xml = member.GetDocumentationCommentXml(cancellationToken: TestContext.Current.CancellationToken);
            if (string.IsNullOrWhiteSpace(xml))
            {
                continue;
            }

            XElement doc = XElement.Parse(xml);
            string id = member.GetDocumentationCommentId()!;
            string? summary = Text(doc.Element("summary"));

            if (IsOverrideOrImplementation(member))
            {
                if (doc.Element("inheritdoc") is null || doc.Element("summary") is not null)
                {
                    violations.Add(id, "overrides or implements a member. Use <inheritdoc/>, and put extra information in <remarks> (ADR 0023).");
                }

                continue;
            }

            switch (member)
            {
                case IPropertySymbol property when ExpectedPropertyPrefix(property) is { } prefix && !StartsWith(summary, prefix):
                    violations.Add(id, "summary must start with \"" + prefix + "\" (ADR 0023).");
                    break;

                case IMethodSymbol { MethodKind: MethodKind.Constructor } constructor when !IsConstructorSummary(summary, constructor.ContainingType):
                    violations.Add(id, "summary must read \"Initializes a new instance of the <see cref=\"...\"/> " + KindWord(constructor.ContainingType) + ".\" (ADR 0023).");
                    break;
            }
        }

        violations.AssertNone("XML documentation conventions");
    }

    private static string ExpectedPropertyPrefix(IPropertySymbol property)
    {
        string verbs = property.SetMethod switch
        {
            null => "Gets",
            { IsInitOnly: true } => "Gets or initializes",
            _ => "Gets or sets",
        };

        return property.Type.SpecialType == SpecialType.System_Boolean ? verbs + " a value indicating whether" : verbs + " ";
    }

    private static bool StartsWith(string? summary, string prefix) =>
        summary is not null
        && summary.StartsWith(prefix, StringComparison.Ordinal)
        && (prefix != "Gets " || !summary.StartsWith("Gets or ", StringComparison.Ordinal));

    private static bool IsConstructorSummary(string? summary, INamedTypeSymbol type) =>
        summary is not null
        && summary.StartsWith("Initializes a new instance of the <see cref=", StringComparison.Ordinal)
        && summary.EndsWith(" " + KindWord(type) + ".", StringComparison.Ordinal);

    private static string KindWord(INamedTypeSymbol type) => type switch
    {
        { TypeKind: TypeKind.Struct } => "structure",
        { IsRecord: true } => "record",
        _ => "class",
    };

    private static bool IsOverrideOrImplementation(ISymbol member)
    {
        if (member is INamedTypeSymbol)
        {
            return false;
        }

        if (member.IsOverride)
        {
            return true;
        }

        bool explicitImplementation = member switch
        {
            IMethodSymbol m => !m.ExplicitInterfaceImplementations.IsEmpty,
            IPropertySymbol p => !p.ExplicitInterfaceImplementations.IsEmpty,
            IEventSymbol e => !e.ExplicitInterfaceImplementations.IsEmpty,
            _ => false,
        };

        return explicitImplementation
            || member.ContainingType.AllInterfaces
                .SelectMany(i => i.GetMembers())
                .Any(i => SymbolEqualityComparer.Default.Equals(member.ContainingType.FindImplementationForInterfaceMember(i), member));
    }

    private static string? Text(XElement? element) =>
        element is null
            ? null
            : Regex.Replace(string.Concat(element.Nodes().Select(n => n.ToString())), @"\s+", " ").Trim();
}
