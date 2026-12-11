using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Iodine.Validation.Policy.Tests;

/// <summary>
/// Reads the public surface of the shipped assemblies as Roslyn symbols, from their built binaries and documentation files.
/// </summary>
internal static class ShippedApi
{
    private static readonly string[] Assemblies =
        ["Iodine.Validation", "Iodine.Validation.AspNetCore", "Iodine.Validation.Testing", "Iodine.Validation.Grpc", "Iodine.Validation.Blazor"];

    private static readonly Lazy<IReadOnlyList<INamedTypeSymbol>> s_types = new(LoadTypes);

    /// <summary>
    /// Gets every type of the shipped assemblies, nested types included, whatever its accessibility.
    /// </summary>
    public static IReadOnlyList<INamedTypeSymbol> Types => s_types.Value;

    /// <summary>
    /// Gets every public or protected type and member of the shipped assemblies.
    /// </summary>
    public static IEnumerable<ISymbol> VisibleMembers => Types.SelectMany(t => t.GetMembers().Prepend(t)).Where(IsVisible);

    /// <summary>
    /// Determines whether a symbol can be seen from outside its assembly.
    /// </summary>
    /// <param name="symbol">The symbol.</param>
    /// <returns><see langword="true"/> if the symbol and every type that contains it are public or protected.</returns>
    public static bool IsVisible(ISymbol symbol)
    {
        for (ISymbol? s = symbol; s is not null and not INamespaceSymbol; s = s.ContainingSymbol)
        {
            if (s.DeclaredAccessibility is not (Accessibility.Public or Accessibility.Protected or Accessibility.ProtectedOrInternal))
            {
                return false;
            }
        }

        return true;
    }

    private static IReadOnlyList<INamedTypeSymbol> LoadTypes()
    {
        var shipped = Assemblies
            .Select(name => Path.Combine(AppContext.BaseDirectory, name + ".dll"))
            .Select(path => MetadataReference.CreateFromFile(path, documentation: new XmlFileDocumentationProvider(Path.ChangeExtension(path, ".xml"))))
            .ToList();

        IEnumerable<MetadataReference> platform = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(p => !Assemblies.Contains(Path.GetFileNameWithoutExtension(p), StringComparer.Ordinal))
            .Select(p => MetadataReference.CreateFromFile(p));

        CSharpCompilation compilation = CSharpCompilation.Create("PolicyProbe", references: platform.Concat(shipped));

        return shipped
            .Select(r => (IAssemblySymbol)compilation.GetAssemblyOrModuleSymbol(r)!)
            .SelectMany(a => TypesIn(a.GlobalNamespace))
            .ToList();
    }

    private static IEnumerable<INamedTypeSymbol> TypesIn(INamespaceOrTypeSymbol container) =>
        container.GetMembers().SelectMany(m => m switch
        {
            INamespaceSymbol ns => TypesIn(ns),
            INamedTypeSymbol type => TypesIn(type).Prepend(type),
            _ => [],
        });
}
