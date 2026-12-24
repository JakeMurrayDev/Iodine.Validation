using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Iodine.Validation.Generator;

internal static class Symbols
{
    public const string ValidatorAttribute = "Iodine.Validation.ValidatorAttribute";
    public const string ValidatorDefaultsAttribute = "Iodine.Validation.ValidatorDefaultsAttribute";
    public const string RuleAttribute = "Iodine.Validation.RuleAttribute";
    public const string RuleStubAttribute = "Iodine.Validation.RuleStubAttribute";
    public const string ValidatorBase = "Iodine.Validation.Validator<T>";
    public const string RuleSet = "Iodine.Validation.RuleSet<T>";
    public const string RuleBuilderMetadataName = "Iodine.Validation.IRuleBuilder`2";
    public const string List = "System.Collections.Generic.List<T>";
    public const string Flags = "System.FlagsAttribute";
    public const string Display = "System.ComponentModel.DataAnnotations.DisplayAttribute";
    public const string JsonPropertyName = "System.Text.Json.Serialization.JsonPropertyNameAttribute";
    public const string JsonSourceGenerationOptions = "System.Text.Json.Serialization.JsonSourceGenerationOptionsAttribute";
    public const string ValueTask = "System.Threading.Tasks.ValueTask<TResult>";
    public const string CancellationToken = "System.Threading.CancellationToken";

    public static readonly SymbolDisplayFormat FullyQualified = SymbolDisplayFormat.FullyQualifiedFormat;

    public static readonly SymbolDisplayFormat FullyQualifiedNullable =
        SymbolDisplayFormat.FullyQualifiedFormat.AddMiscellaneousOptions(SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier);

    public static string Name(ISymbol symbol) => symbol.OriginalDefinition.ToDisplayString();

    public static bool Is(ITypeSymbol? type, string name) => type is not null && Name(type) == name;

    public static AttributeData? Attribute(ISymbol symbol, string name) =>
        symbol.GetAttributes().FirstOrDefault(a => Is(a.AttributeClass, name));

    public static bool HasAttribute(ISymbol symbol, string name) => Attribute(symbol, name) is not null;

    public static TypedConstant? NamedArgument(AttributeData attribute, string name)
    {
        foreach (KeyValuePair<string, TypedConstant> pair in attribute.NamedArguments)
        {
            if (pair.Key == name)
            {
                return pair.Value;
            }
        }

        return null;
    }

    public static string? NamedString(AttributeData? attribute, string name) =>
        attribute is not null && NamedArgument(attribute, name) is { Value: string value } ? value : null;

    public static bool IsNullableValueType(ITypeSymbol type) =>
        type.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T;

    public static bool CanBeNull(ITypeSymbol type) => !type.IsValueType || IsNullableValueType(type);

    public static ITypeSymbol? ValidatedType(INamedTypeSymbol validator)
    {
        for (INamedTypeSymbol? t = validator.BaseType; t is not null; t = t.BaseType)
        {
            if (Is(t, ValidatorBase))
            {
                return t.TypeArguments[0];
            }
        }

        return null;
    }

    public static bool IsSourceValidator(INamedTypeSymbol type, Compilation compilation) =>
        HasAttribute(type.OriginalDefinition, ValidatorAttribute)
        && IsInCompilation(type, compilation);

    public static bool IsInCompilation(INamedTypeSymbol type, Compilation compilation) =>
        SymbolEqualityComparer.Default.Equals(type.ContainingAssembly, compilation.Assembly);

    public static bool IsValidator(INamedTypeSymbol type, Compilation compilation) =>
        HasAttribute(type.OriginalDefinition, ValidatorAttribute)
        && (IsInCompilation(type, compilation) || (GeneratedSets(type) is not null && (HasValidateInto(type) || HasValidateIntoAsync(type))));

    public static bool IsMetadataAsyncValidator(INamedTypeSymbol type, Compilation compilation) =>
        !IsInCompilation(type, compilation) && HasValidateIntoAsync(type) && !HasValidateInto(type);

    public static bool IsAsyncCheck(ITypeSymbol? returnType) =>
        returnType is INamedTypeSymbol { TypeArguments.Length: 1 } named
        && Is(named, ValueTask)
        && named.TypeArguments[0].SpecialType == SpecialType.System_Boolean;

    public static bool IsCancellationToken(ITypeSymbol? type) => type is not null && Name(type) == CancellationToken;

    public static bool TakesCancellationToken(IMethodSymbol method) =>
        method.Parameters.Length > 0 && IsCancellationToken(method.Parameters[method.Parameters.Length - 1].Type);

    public static bool IsAsyncRule(IMethodSymbol method) => IsAsyncCheck(method.ReturnType) && TakesCancellationToken(method);

    public static INamedTypeSymbol? GeneratedSets(INamedTypeSymbol validator) =>
        validator.GetTypeMembers("Sets").FirstOrDefault(static t => t.TypeKind == TypeKind.Enum);

    public static bool HasGeneratedInstance(INamedTypeSymbol validator) =>
        validator.GetMembers("Instance").OfType<IPropertySymbol>().Any(p => p.IsStatic && SymbolEqualityComparer.Default.Equals(p.Type, validator));

    private static bool HasValidateInto(INamedTypeSymbol validator) =>
        validator.GetMembers("ValidateInto").OfType<IMethodSymbol>().Any(static m => !m.IsStatic && m.DeclaredAccessibility == Accessibility.Public && m.Parameters.Length == 4);

    private static bool HasValidateIntoAsync(INamedTypeSymbol validator) =>
        validator.GetMembers("ValidateIntoAsync").OfType<IMethodSymbol>().Any(static m => !m.IsStatic && m.DeclaredAccessibility == Accessibility.Public && m.Parameters.Length == 5);

    public static bool HasInstance(INamedTypeSymbol validator)
    {
        foreach (SyntaxReference reference in validator.OriginalDefinition.DeclaringSyntaxReferences)
        {
            if (reference.GetSyntax() is TypeDeclarationSyntax { ParameterList.Parameters.Count: > 0 })
            {
                return false;
            }
        }

        return validator.InstanceConstructors.Any(static c => c.Parameters.IsEmpty);
    }

    public static bool IsPrimaryParameter(ISymbol? symbol, INamedTypeSymbol validator) =>
        symbol is IParameterSymbol { ContainingSymbol: IMethodSymbol { MethodKind: MethodKind.Constructor } constructor }
        && SymbolEqualityComparer.Default.Equals(constructor.ContainingType, validator)
        && constructor.DeclaringSyntaxReferences.Any(static r => r.GetSyntax() is TypeDeclarationSyntax);

    public static IMethodSymbol? RulesMethod(INamedTypeSymbol validator) =>
        validator.OriginalDefinition.GetMembers("Rules").OfType<IMethodSymbol>().FirstOrDefault(static m => m.Parameters.Length == 1);

    public static MethodDeclarationSyntax? RulesSyntax(INamedTypeSymbol validator) =>
        RulesMethod(validator)?.DeclaringSyntaxReferences.Select(static r => r.GetSyntax()).OfType<MethodDeclarationSyntax>().FirstOrDefault();

    public static ISymbol? FindMember(ITypeSymbol type, string name)
    {
        foreach (ITypeSymbol candidate in SelfAndBases(type))
        {
            foreach (ISymbol member in candidate.GetMembers(name))
            {
                if (member is IPropertySymbol { IsStatic: false, IsIndexer: false } or IFieldSymbol { IsStatic: false })
                {
                    return member;
                }
            }
        }

        return null;
    }

    public static ITypeSymbol MemberType(ISymbol member) => member switch
    {
        IPropertySymbol p => p.Type,
        IFieldSymbol f => f.Type,
        IMethodSymbol m => m.ReturnType,
        _ => throw new System.InvalidOperationException(member.Kind.ToString()),
    };

    public static IEnumerable<ITypeSymbol> SelfAndBases(ITypeSymbol type)
    {
        if (type is ITypeParameterSymbol parameter)
        {
            foreach (ITypeSymbol constraint in parameter.ConstraintTypes)
            {
                foreach (ITypeSymbol t in SelfAndBases(constraint))
                {
                    yield return t;
                }
            }

            yield break;
        }

        for (ITypeSymbol? t = type; t is not null; t = t.BaseType)
        {
            yield return t;
        }

        if (type.TypeKind == TypeKind.Interface)
        {
            foreach (INamedTypeSymbol i in type.AllInterfaces)
            {
                yield return i;
            }
        }
    }

    public static ITypeSymbol? EnumerableElementType(ITypeSymbol type)
    {
        if (type is IArrayTypeSymbol array)
        {
            return array.ElementType;
        }

        if (type.OriginalDefinition.SpecialType == SpecialType.System_Collections_Generic_IEnumerable_T)
        {
            return ((INamedTypeSymbol)type).TypeArguments[0];
        }

        foreach (INamedTypeSymbol i in type.AllInterfaces)
        {
            if (i.OriginalDefinition.SpecialType == SpecialType.System_Collections_Generic_IEnumerable_T)
            {
                return i.TypeArguments[0];
            }
        }

        return null;
    }

    public static ITypeSymbol? DictionaryValueType(ITypeSymbol type)
    {
        const string ReadOnlyDictionary = "System.Collections.Generic.IReadOnlyDictionary<TKey, TValue>";
        if (Is(type, ReadOnlyDictionary))
        {
            return ((INamedTypeSymbol)type).TypeArguments[1];
        }

        foreach (INamedTypeSymbol i in type.AllInterfaces)
        {
            if (Is(i, ReadOnlyDictionary))
            {
                return i.TypeArguments[1];
            }
        }

        return null;
    }

    public static T? Only<T>(IReadOnlyList<T> items)
        where T : class => items.Count == 1 ? items[0] : null;

    public static string PascalCase(string name) =>
        name.Length == 0 || char.IsUpper(name[0]) ? name : char.ToUpperInvariant(name[0]) + name.Substring(1);
}
