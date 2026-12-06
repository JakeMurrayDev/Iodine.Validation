using System.Linq;
using Microsoft.CodeAnalysis;

namespace Iodine.Validation.Generator;

internal static class ProtoSymbols
{
    public const string MessageInterface = "Google.Protobuf.IMessage<T>";
    public const string RepeatedField = "Google.Protobuf.Collections.RepeatedField<T>";
    public const string MapField = "Google.Protobuf.Collections.MapField<TKey, TValue>";
    public const string ByteString = "Google.Protobuf.ByteString";

    private const string OneofCaseSuffix = "OneofCase";
    private const string HasPrefix = "Has";
    private const string FieldNumberSuffix = "FieldNumber";

    public static bool IsMessage(ITypeSymbol? type) =>
        type is INamedTypeSymbol { TypeKind: TypeKind.Class } named && named.AllInterfaces.Any(static i => Symbols.Is(i, MessageInterface));

    public static bool IsField(ISymbol member) =>
        member is IPropertySymbol { IsStatic: false } && IsMessage(member.ContainingType) && FieldNumber(member) is not null;

    public static int? FieldNumber(ISymbol member)
    {
        foreach (ISymbol candidate in member.ContainingType.GetMembers(member.Name + FieldNumberSuffix))
        {
            if (candidate is IFieldSymbol { IsConst: true, ConstantValue: int number })
            {
                return number;
            }
        }

        return null;
    }

    public static string? PresenceProperty(ISymbol member)
    {
        if (!IsField(member))
        {
            return null;
        }

        foreach (ISymbol candidate in member.ContainingType.GetMembers(HasPrefix + member.Name))
        {
            if (candidate is IPropertySymbol { IsStatic: false, Type.SpecialType: SpecialType.System_Boolean })
            {
                return candidate.Name;
            }
        }

        return null;
    }

    public static bool IsAlwaysPresent(ISymbol member, ProtoNames names)
    {
        if (!IsField(member) || PresenceProperty(member) is not null)
        {
            return false;
        }

        ITypeSymbol type = Symbols.MemberType(member);
        if (type.SpecialType == SpecialType.System_String || Symbols.Is(type, ByteString))
        {
            return names.Descriptor(member) is { IsMessage: false };
        }

        return (type.IsValueType && !Symbols.IsNullableValueType(type))
            || Symbols.Is(type, RepeatedField)
            || Symbols.Is(type, MapField);
    }

    public static string? OneofName(ISymbol member)
    {
        const string CaseSuffix = "Case";
        return member is IPropertySymbol { IsStatic: false, Type: var type }
            && member.Name.Length > CaseSuffix.Length
            && member.Name.EndsWith(CaseSuffix, System.StringComparison.Ordinal)
            && IsOneofCase(type)
            && SymbolEqualityComparer.Default.Equals(type.ContainingType, member.ContainingType)
                ? member.Name.Substring(0, member.Name.Length - CaseSuffix.Length)
                : null;
    }

    public static bool IsOneofCase(ITypeSymbol type) =>
        type.TypeKind == TypeKind.Enum
        && type.Name.EndsWith(OneofCaseSuffix, System.StringComparison.Ordinal)
        && IsMessage(type.ContainingType);
}
