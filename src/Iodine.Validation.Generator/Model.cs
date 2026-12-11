using Microsoft.CodeAnalysis.Text;

namespace Iodine.Validation.Generator;

internal enum RuleNodeKind
{
    Chain,
    ObjectRule,
    Condition,
    RuleSet,
    Include,
    Cases,
    Parallel,
}

internal enum CollectionKind
{
    None,
    Array,
    List,
    IndexedInterface,
    Enumerable,
    Repeated,
    MapEntries,
    MapValues,
}

internal enum RuleCallKind
{
    Check,
    Child,
    Cases,
}

internal enum CaseDispatch
{
    TypeTest,
    UnionValue,
    UnionTryGetValue,
}

internal enum SeverityKind
{
    Error = 0,
    Warning = 1,
    Info = 2,
}

internal enum LifetimeKind
{
    Singleton = 0,
    Scoped = 1,
    Transient = 2,
}

internal sealed record TypeDeclarationModel(string Keyword, string Name, string MetadataName);

internal sealed record DiagnosticModel(
    string Id,
    string FilePath,
    TextSpan Span,
    LinePositionSpan LineSpan,
    EquatableArray<string> MessageArgs);

internal sealed record StaticArgModel(string FieldName, string Type, string Initializer);

internal sealed record RuleArgModel(string Name, string ValueExpression);

internal sealed record DescriptorModel(
    string Code,
    string DisplayName,
    string PropertyName,
    string Template,
    SeverityKind Severity,
    EquatableArray<string> LocalizationKeys,
    EquatableArray<RuleArgModel> Args,
    string? ComparisonName);

internal sealed record ChildModel(
    string ValidatorType,
    string Accessor,
    string SetsType,
    EquatableArray<string> SetNames,
    bool ValueCanBeNull,
    string Key = "",
    bool IsAsync = false);

internal sealed record CaseModel(
    string CaseType,
    CaseDispatch Dispatch,
    EquatableArray<RuleNodeModel> Nodes);

internal sealed record CaseSwitchModel(
    bool UnwrapNull,
    EquatableArray<CaseModel> Cases);

internal sealed record RuleCallModel(
    RuleCallKind Kind,
    string? FailureCondition,
    DescriptorModel? Descriptor,
    ChildModel? Child,
    CaseSwitchModel? Cases = null,
    bool IsAsync = false,
    bool InlineSafe = false);

internal sealed record ChainModel(
    string ValueExpression,
    EquatableArray<string> NullGuards,
    string ValueType,
    bool IsForEach,
    CollectionKind CollectionKind,
    string? ElementType,
    string Path,
    string? Condition,
    bool StopOnFailure,
    bool IncludeValue,
    EquatableArray<RuleCallModel> Rules,
    bool EvenIfInvalid = false,
    int MaxDegree = 0,
    string PathName = "",
    string? OwnerExpression = null,
    string? MemberName = null);

internal sealed record ObjectRuleModel(
    string FailureCondition,
    DescriptorModel Descriptor,
    bool EvenIfPropertiesInvalid,
    bool IncludeValue);

internal sealed record RuleNodeModel(
    RuleNodeKind Kind,
    ChainModel? Chain,
    ObjectRuleModel? ObjectRule,
    string? Condition,
    string? SetName,
    ChildModel? Include,
    EquatableArray<RuleNodeModel> Children,
    CaseSwitchModel? Cases = null);

internal sealed record ValidatorModel(
    string? Namespace,
    EquatableArray<TypeDeclarationModel> TypeChain,
    string FullyQualifiedName,
    string? ModelType,
    bool ModelIsReferenceType,
    bool IsGeneric,
    bool HasInstance,
    bool StopOnFirstFailure,
    LifetimeKind Lifetime,
    EquatableArray<string> SetNames,
    EquatableArray<string> Usings,
    EquatableArray<StaticArgModel> StaticArgs,
    EquatableArray<RuleNodeModel> Nodes,
    EquatableArray<DiagnosticModel> Diagnostics,
    bool ParallelExecution = false)
{
    public string HintName =>
        (Namespace is null ? "" : Namespace + ".")
        + string.Join(".", System.Linq.Enumerable.Select(TypeChain.AsImmutableArray(), static t => t.MetadataName))
        + ".g.cs";
}

internal sealed record RuleParameterModel(string Name, string Type);

internal sealed record RuleStubModel(
    string? Namespace,
    string ContainingType,
    string ContainingTypeName,
    bool IsPublic,
    string MethodName,
    EquatableArray<string> TypeParameters,
    EquatableArray<string> Constraints,
    string ValueType,
    EquatableArray<RuleParameterModel> Parameters,
    EquatableArray<DiagnosticModel> Diagnostics);

internal sealed record RegistrationModel(string ValidatorType, string ModelType, LifetimeKind Lifetime, bool IsAsync = false);

internal sealed record AsyncGraphNode(string Key, bool DirectlyAsync, EquatableArray<string> References);
