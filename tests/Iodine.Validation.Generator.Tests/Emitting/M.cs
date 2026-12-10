using System.Collections.Immutable;

namespace Iodine.Validation.Generator.Tests.Emitting;

internal static class M
{
    public static EquatableArray<T> Arr<T>(params T[] items)
        where T : IEquatable<T> => new(ImmutableArray.Create(items));

    public static DescriptorModel Desc(string code, string property, SeverityKind severity = SeverityKind.Error, params RuleArgModel[] args) =>
        new(code, property, property, "{DisplayName} failed " + code + ".", severity, Arr(code + "_Error"), Arr(args), null);

    public static RuleCallModel Check(string failure, DescriptorModel descriptor) => new(RuleCallKind.Check, failure, descriptor, null);

    public static RuleCallModel Check(string failure, string code, string property, SeverityKind severity = SeverityKind.Error) =>
        Check(failure, Desc(code, property, severity));

    public static ChildModel Child(string validatorType, bool canBeNull = true, params string[] sets) =>
        new(validatorType, validatorType + ".Instance", validatorType + ".Sets", Arr(sets), canBeNull, validatorType);

    public static RuleCallModel ChildCall(ChildModel child) => new(RuleCallKind.Child, null, null, child);

    public static ChainModel Chain(string value, string valueType, string path, params RuleCallModel[] rules) =>
        new(value, default, valueType, false, CollectionKind.None, null, path, null, true, false, Arr(rules), PathName: PathNames.FromPath(path));

    public static ChainModel ForEach(string collection, string collectionType, CollectionKind kind, string elementType, string path, params RuleCallModel[] rules) =>
        new(collection, default, collectionType, true, kind, elementType, path, null, true, false, Arr(rules), PathName: PathNames.FromPath(path));

    public static RuleNodeModel Node(ChainModel chain) => new(RuleNodeKind.Chain, chain, null, null, null, null, default);

    public static RuleNodeModel Object(string failure, DescriptorModel descriptor, bool evenIfPropertiesInvalid = false, bool includeValue = false) =>
        new(RuleNodeKind.ObjectRule, null, new ObjectRuleModel(failure, descriptor, evenIfPropertiesInvalid, includeValue), null, null, null, default);

    public static RuleNodeModel When(string condition, params RuleNodeModel[] children) =>
        new(RuleNodeKind.Condition, null, null, condition, null, null, Arr(children));

    public static RuleNodeModel Set(string name, params RuleNodeModel[] children) =>
        new(RuleNodeKind.RuleSet, null, null, null, name, null, Arr(children));

    public static RuleNodeModel Include(ChildModel validator) =>
        new(RuleNodeKind.Include, null, null, null, null, validator, default);

    public static ValidatorModel Validator(string? ns, string name, string modelType, params RuleNodeModel[] nodes) =>
        new(
            ns,
            Arr(new TypeDeclarationModel("class", name, name)),
            "global::" + (ns is null ? "" : ns + ".") + name,
            modelType,
            ModelIsReferenceType: true,
            IsGeneric: false,
            HasInstance: true,
            StopOnFirstFailure: false,
            LifetimeKind.Singleton,
            SetNames: default,
            Usings: Arr("using Iodine.Validation;"),
            StaticArgs: default,
            Arr(nodes),
            Diagnostics: default);
}
