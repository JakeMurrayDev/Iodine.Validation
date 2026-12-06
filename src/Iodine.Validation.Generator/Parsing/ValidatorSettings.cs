using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;

namespace Iodine.Validation.Generator;

internal enum PathNamingKind
{
    Member = 0,
    CamelCase = 1,
    Json = 2,
    Proto = 3,
    ProtoJson = 4,
}

internal sealed class ValidatorSettings
{
    private const int WebDefaults = 1;

    private ValidatorSettings(bool stopOnFirstFailure, bool includeValues, LifetimeKind lifetime, PathNamingKind pathNaming, NamingPolicyKind jsonPolicy, ProtoNames protoNames, bool parallel)
    {
        ProtoNames = protoNames;
        ParallelExecution = parallel;
        StopOnFirstFailure = stopOnFirstFailure;
        IncludeValues = includeValues;
        Lifetime = lifetime;
        PathNaming = pathNaming;
        JsonPolicy = jsonPolicy;
    }

    public bool StopOnFirstFailure { get; }

    public bool IncludeValues { get; }

    public bool ParallelExecution { get; }

    public LifetimeKind Lifetime { get; }

    public PathNamingKind PathNaming { get; }

    public NamingPolicyKind JsonPolicy { get; }

    public ProtoNames ProtoNames { get; }

    public static ValidatorSettings Read(ImmutableArray<AttributeData> validatorAttributes, Compilation compilation, CancellationToken cancellationToken)
    {
        AttributeData? validator = validatorAttributes.FirstOrDefault();
        AttributeData? defaults = compilation.Assembly.GetAttributes().FirstOrDefault(a => Symbols.Is(a.AttributeClass, Symbols.ValidatorDefaultsAttribute));

        bool stop = Bool(validator, "StopOnFirstFailure");
        bool includeValues = Bool(validator, "IncludeValues");
        var lifetime = (LifetimeKind)(Int(validator, "Lifetime") ?? 0);
        var pathNaming = (PathNamingKind)(Int(validator, "PathNaming") ?? Int(defaults, "PathNaming") ?? 0);
        NamingPolicyKind policy = ReadJsonPolicy(validator) ?? ReadJsonPolicy(defaults) ?? NamingPolicyKind.CamelCase;

        bool parallel = Int(validator, "AsyncExecution") == 1;

        return new ValidatorSettings(stop, includeValues, lifetime, pathNaming, policy, new ProtoNames(compilation, cancellationToken), parallel);
    }

    public string SegmentName(ISymbol member)
    {
        switch (PathNaming)
        {
            case PathNamingKind.CamelCase:
                return NamingPolicy.CamelCase(member.Name);
            case PathNamingKind.Json:
                AttributeData? attribute = Symbols.Attribute(member, Symbols.JsonPropertyName);
                if (attribute is { ConstructorArguments.Length: 1 } && attribute.ConstructorArguments[0].Value is string name)
                {
                    return name;
                }

                return NamingPolicy.Apply(JsonPolicy, member.Name);
            case PathNamingKind.Proto:
                return ProtoNames.FieldName(member) ?? member.Name;
            case PathNamingKind.ProtoJson:
                return ProtoNames.JsonName(member) ?? NamingPolicy.CamelCase(member.Name);
            default:
                return member.Name;
        }
    }

    private static NamingPolicyKind? ReadJsonPolicy(AttributeData? attribute)
    {
        if (attribute is null)
        {
            return null;
        }

        if (Int(attribute, "JsonNamingPolicy") is { } policy)
        {
            return (NamingPolicyKind)policy;
        }

        if (Symbols.NamedArgument(attribute, "JsonContext") is { Value: INamedTypeSymbol context })
        {
            return ContextPolicy(context);
        }

        return null;
    }

    private static NamingPolicyKind ContextPolicy(INamedTypeSymbol context)
    {
        AttributeData? options = Symbols.Attribute(context, Symbols.JsonSourceGenerationOptions);
        if (options is null)
        {
            return NamingPolicyKind.None;
        }

        if (Int(options, "PropertyNamingPolicy") is { } policy)
        {
            return (NamingPolicyKind)policy;
        }

        return options.ConstructorArguments.Length == 1 && options.ConstructorArguments[0].Value is int defaults && defaults == WebDefaults
            ? NamingPolicyKind.CamelCase
            : NamingPolicyKind.None;
    }

    private static int? Int(AttributeData? attribute, string name) =>
        attribute is not null && Symbols.NamedArgument(attribute, name) is { Value: int value } ? value : null;

    private static bool Bool(AttributeData? attribute, string name) =>
        attribute is not null && Symbols.NamedArgument(attribute, name) is { Value: true };
}
