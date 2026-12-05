using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;

namespace Iodine.Validation.Generator;

internal static class RulesParser
{
    public static ValidatorModel Parse(GeneratorAttributeSyntaxContext context, CancellationToken cancellationToken)
    {
        var symbol = (INamedTypeSymbol)context.TargetSymbol;
        string? ns = symbol.ContainingNamespace.IsGlobalNamespace ? null : symbol.ContainingNamespace.ToDisplayString();

        ImmutableArray<TypeDeclarationModel>.Builder chain = ImmutableArray.CreateBuilder<TypeDeclarationModel>();
        for (INamedTypeSymbol? t = symbol; t is not null; t = t.ContainingType)
        {
            chain.Insert(0, CreateTypeDeclaration(t));
        }

        return new ValidatorModel(
            ns,
            new EquatableArray<TypeDeclarationModel>(chain.ToImmutable()),
            symbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            ModelType: null,
            ModelIsReferenceType: false,
            IsGeneric: !symbol.TypeParameters.IsEmpty,
            HasInstance: false,
            StopOnFirstFailure: false,
            Lifetime: LifetimeKind.Singleton,
            SetNames: default,
            Usings: default,
            StaticArgs: default,
            Nodes: default,
            Diagnostics: default);
    }

    private static TypeDeclarationModel CreateTypeDeclaration(INamedTypeSymbol symbol)
    {
        string keyword = symbol switch
        {
            { IsRecord: true, TypeKind: TypeKind.Struct } => "record struct",
            { IsRecord: true } => "record",
            { TypeKind: TypeKind.Struct } => "struct",
            { TypeKind: TypeKind.Interface } => "interface",
            _ => "class",
        };

        string name = symbol.TypeParameters.IsEmpty
            ? symbol.Name
            : symbol.Name + "<" + string.Join(", ", symbol.TypeParameters.Select(static p => p.Name)) + ">";

        return new TypeDeclarationModel(keyword, name, symbol.MetadataName);
    }
}
