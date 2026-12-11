using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Iodine.Validation.Generator;

internal static class ChainParser
{
    public const string DefaultTemplate = "{DisplayName} is invalid.";

    private const string PresenceRules = "Iodine.Validation.PresenceRules";
    private const string PresenceNotNull = "NotNull";
    private const string PresenceNull = "Null";

    private static readonly string[] SeverityNames = ["Error", "Warning", "Info"];
    private static readonly string[] CascadeNames = ["Stop", "Continue"];

    public static RuleNodeModel? ParseProperty(ParserContext context, List<FluentCall> calls, Scope scope)
    {
        FluentCall root = calls[0];
        bool values = root.Name == "RuleForEachValue";
        bool forEach = values || root.Name == "RuleForEach";
        if (Symbols.Only(root.Arguments) is not { NameColon: null } argument)
        {
            context.Report(DiagnosticDescriptors.InvalidSelector, root.Invocation.ArgumentList, DiagnosticFactory.Shorten(root.Invocation.ArgumentList));
            return null;
        }

        Selector? selector = Selectors.Parse(context, argument.Expression);
        ITypeSymbol? element = selector is null || !forEach
            ? null
            : values ? Symbols.DictionaryValueType(selector.Type) : Symbols.EnumerableElementType(selector.Type);
        if (selector is null || (forEach && element is null))
        {
            context.Report(DiagnosticDescriptors.InvalidSelector, argument, DiagnosticFactory.Shorten(argument));
            return null;
        }

        ITypeSymbol valueType = element ?? selector.Type;
        var conditions = new List<string>();
        var drafts = new List<Draft>();
        bool sawRule = false;
        string? displayName = null;
        string? path = null;
        bool stop = true;
        bool includeValue = context.Settings.IncludeValues;
        CaseSwitchParser? cases = null;
        Draft? casesDraft = null;
        bool casesClosed = false;
        FluentCall? evenIfInvalid = null;
        int maxDegree = 0;

        foreach (FluentCall call in calls.Skip(1))
        {
            if (call.Name != "Case" && cases is not null && !IsChainOption(call.Name))
            {
                casesDraft!.Cases = cases.Build();
                cases = null;
                casesClosed = true;
            }

            switch (call.Name)
            {
                case "Case":
                    sawRule = true;
                    if (cases is null)
                    {
                        if (casesClosed)
                        {
                            context.Report(DiagnosticDescriptors.CasesNotContiguous, call.NameSyntax);
                        }

                        cases = new CaseSwitchParser(context, valueType, inChain: true);
                        casesDraft = Draft.ForCases();
                        drafts.Add(casesDraft);
                    }

                    cases.Add(call, scope);
                    break;

                case "When" or "Unless":
                    if (sawRule)
                    {
                        context.Report(DiagnosticDescriptors.ConditionAfterRule, call.NameSyntax, call.Name);
                    }
                    else if (Predicates.Lower(context, call, PredicateKind.Instance, scope) is { } condition)
                    {
                        conditions.Add(call.Name == "When" ? condition : "!" + condition);
                    }

                    break;

                case "Must":
                    sawRule = true;
                    string? predicate = Predicates.Lower(context, call, PredicateKind.Value, scope);
                    drafts.Add(predicate is null ? Draft.Dropped : Draft.Check("!" + predicate, "Must", null, null, []));
                    break;

                case "MustAsync":
                    sawRule = true;
                    drafts.Add(AsyncCheck(context, call, scope));
                    break;

                case "EvenIfInvalid":
                    evenIfInvalid = call;
                    break;

                case "InParallel":
                    maxDegree = MaxDegree(context, call, forEach, selector.MemberPath) ?? maxDegree;
                    break;

                case "SetValidator":
                    sawRule = true;
                    ChildModel? child = Children.Resolve(context, call, valueType);
                    drafts.Add(child is null ? Draft.Dropped : Draft.ForChild(child));
                    break;

                case "WithMessage" or "WithCode" or "WithSeverity":
                    ApplyRuleModifier(context, call, drafts.Count == 0 ? null : drafts[drafts.Count - 1]);
                    break;

                case "WithName":
                    displayName = ConstantString(context, call) ?? displayName;
                    break;

                case "WithPath":
                    path = ConstantString(context, call) ?? path;
                    break;

                case "Cascade":
                    stop = ConstantEnum(context, call, CascadeNames) is not { } mode ? stop : mode == 0;
                    break;

                case "IncludeValue":
                    includeValue = true;
                    break;

                default:
                    sawRule = true;
                    drafts.Add(Rule(context, call, valueType, forEach ? null : selector));
                    break;
            }
        }

        if (cases is not null)
        {
            casesDraft!.Cases = cases.Build();
        }

        if (!sawRule)
        {
            context.Report(DiagnosticDescriptors.EmptyRuleChain, root.Invocation, selector.MemberPath);
            return null;
        }

        if (evenIfInvalid is not null && !drafts.Any(static d => d.IsAsync))
        {
            context.Report(DiagnosticDescriptors.EvenIfInvalidWithoutAsyncRules, evenIfInvalid.NameSyntax, selector.MemberPath);
        }

        if ((context.InParallel || maxDegree > 0) && context.DatabaseDependency() is { } database)
        {
            foreach (Draft draft in drafts)
            {
                if (draft.IsAsync && draft.UsesInstance && draft.Syntax is not null)
                {
                    context.Report(DiagnosticDescriptors.ParallelSharedDatabase, draft.Syntax.NameSyntax, draft.Syntax.Name, database);
                }
            }
        }

        string chainDisplayName = displayName ?? DefaultDisplayName(selector, path);
        var rules = ImmutableArray.CreateBuilder<RuleCallModel>();
        foreach (Draft draft in drafts)
        {
            if (draft.Child is not null)
            {
                rules.Add(new RuleCallModel(RuleCallKind.Child, null, null, draft.Child));
            }
            else if (draft.Cases is not null)
            {
                rules.Add(new RuleCallModel(RuleCallKind.Cases, null, null, null, draft.Cases));
            }
            else if (draft.FailureCondition is not null)
            {
                string code = draft.WithCode ?? draft.RuleCode ?? draft.MethodName!;
                var descriptor = new DescriptorModel(
                    code,
                    chainDisplayName,
                    selector.MemberPath,
                    draft.WithMessage ?? draft.RuleMessage ?? DefaultTemplate,
                    draft.Severity,
                    Keys(context.ModelTypeName + "_" + selector.KeyPath, context.ModelTypeName, code),
                    new EquatableArray<RuleArgModel>([.. draft.Args]),
                    draft.ComparisonName);
                rules.Add(new RuleCallModel(RuleCallKind.Check, draft.FailureCondition, descriptor, null, IsAsync: draft.IsAsync, InlineSafe: draft.InlineSafe));
            }
        }

        if (rules.Count == 0)
        {
            return null;
        }

        var chain = new ChainModel(
            selector.ValueExpression,
            new EquatableArray<string>(selector.NullGuards),
            selector.Type.ToDisplayString(Symbols.FullyQualifiedNullable),
            forEach,
            forEach ? Classify(selector.Type, values) : CollectionKind.None,
            element?.ToDisplayString(Symbols.FullyQualifiedNullable),
            path ?? selector.Path,
            conditions.Count == 0 ? null : string.Join(" && ", conditions),
            stop,
            includeValue,
            new EquatableArray<RuleCallModel>(rules.ToImmutable()),
            evenIfInvalid is not null,
            maxDegree,
            path is null ? PathNames.FromMembers(selector.MemberPath) : PathNames.FromPath(path),
            selector.OwnerExpression,
            selector.Member.Name);

        return new RuleNodeModel(RuleNodeKind.Chain, chain, null, null, null, null, default);
    }

    public static RuleNodeModel? ParseObject(ParserContext context, List<FluentCall> calls, Scope scope)
    {
        string? predicate = Predicates.Lower(context, calls[0], PredicateKind.Instance, scope);
        Draft draft = predicate is null ? Draft.Dropped : Draft.Check("!" + predicate, "Must", null, null, []);
        string? displayName = null;
        bool evenIfPropertiesInvalid = false;

        foreach (FluentCall call in calls.Skip(1))
        {
            switch (call.Name)
            {
                case "WithMessage" or "WithCode" or "WithSeverity":
                    ApplyRuleModifier(context, call, draft);
                    break;
                case "WithName":
                    displayName = ConstantString(context, call) ?? displayName;
                    break;
                case "EvenIfPropertiesInvalid":
                    evenIfPropertiesInvalid = true;
                    break;
                default:
                    context.Report(DiagnosticDescriptors.NotARuleSetCall, call.NameSyntax, call.Name, scope.ParameterName);
                    break;
            }
        }

        if (draft.FailureCondition is null)
        {
            return null;
        }

        string code = draft.WithCode ?? "Must";
        var descriptor = new DescriptorModel(
            code,
            displayName ?? context.ModelTypeName,
            "",
            draft.WithMessage ?? DefaultTemplate,
            draft.Severity,
            new EquatableArray<string>([context.ModelTypeName + "_" + code + "_Error", code + "_Error"]),
            default,
            null);

        var rule = new ObjectRuleModel(draft.FailureCondition, descriptor, evenIfPropertiesInvalid, context.Settings.IncludeValues);
        return new RuleNodeModel(RuleNodeKind.ObjectRule, null, rule, null, null, null, default);
    }

    private static Draft Rule(ParserContext context, FluentCall call, ITypeSymbol valueType, Selector? member)
    {
        ResolvedRule? rule = RuleResolver.Resolve(context, call, valueType);
        if (rule is null)
        {
            context.Report(
                DiagnosticDescriptors.UnknownRule,
                call.NameSyntax,
                call.Name,
                valueType.ToDisplayString(),
                call.Arguments.Count.ToString(System.Globalization.CultureInfo.InvariantCulture));
            return Draft.Dropped;
        }

        if (member is not null && PresenceCheck(context, call, rule, member) is { } presence)
        {
            return presence;
        }

        if (EnumCheck.IsBuiltIn(rule.Method) && EnumCheck.FailureCondition(valueType) is { } enumCondition)
        {
            return Draft.Check(enumCondition, rule.Method.Name, rule.Code, rule.Message, [], inlineSafe: true);
        }

        if (EnumNameCheck.IsBuiltIn(rule.Method))
        {
            return EnumNameCheck.FailureCondition(context, call, rule.Target) is { } enumNameCondition
                ? Draft.Check(enumNameCondition, rule.Method.Name, rule.Code, rule.Message, [], inlineSafe: true)
                : Draft.Dropped;
        }

        int staticArgs = context.StaticArgCount;
        RuleCallParts? parts = RuleArguments.Parse(context, call, rule);
        if (parts is null)
        {
            context.RemoveStaticArgsFrom(staticArgs);
            return Draft.Dropped;
        }

        bool isAsync = Symbols.IsAsyncRule(rule.Method);
        if (isAsync)
        {
            parts.CallArguments.Add(Selectors.CancellationToken);
        }

        string check;
        if (!isAsync && InlineRules.TryInline(context, call, rule, valueType, parts) is { } inlined)
        {
            check = inlined;
        }
        else
        {
            string invocation = rule.Target + "(" + string.Join(", ", parts.CallArguments) + ")";
            check = isAsync ? "!await " + invocation + ".ConfigureAwait(false)" : "!" + invocation;
        }

        string failure = parts.Guards.Count == 0
            ? check
            : string.Join(" && ", parts.Guards.Select(static g => g + " is not null")) + " && " + check;

        Draft draft = Draft.Check(failure, rule.Method.Name, rule.Code, rule.Message, parts.Args, inlineSafe: !isAsync && InlineRules.IsBuiltInRuleType(rule.Method));
        draft.ComparisonName = parts.ComparisonName;
        draft.IsAsync = isAsync;
        draft.Syntax = call;
        return draft;
    }

    private static Draft? PresenceCheck(ParserContext context, FluentCall call, ResolvedRule rule, Selector member)
    {
        string name = rule.Method.Name;
        if (name is not (PresenceNotNull or PresenceNull)
            || rule.Method.ContainingType.ToDisplayString() != PresenceRules)
        {
            return null;
        }

        if (member.PresenceExpression is { } has)
        {
            return Draft.Check(name == PresenceNotNull ? "!" + has : has, name, rule.Code, rule.Message, [], inlineSafe: true);
        }

        if (name == PresenceNotNull && ProtoSymbols.IsAlwaysPresent(member.Member, context.Settings.ProtoNames))
        {
            context.Report(DiagnosticDescriptors.ProtoFieldWithoutPresence, call.NameSyntax, member.MemberPath);
        }

        return null;
    }

    private static Draft AsyncCheck(ParserContext context, FluentCall call, Scope scope)
    {
        AsyncCheck? check = Predicates.LowerAsync(context, call, scope);
        if (check is null)
        {
            return Draft.Dropped;
        }

        bool isRule = check.Method is not null && Symbols.HasAttribute(check.Method, Symbols.RuleAttribute);
        AttributeData? attribute = isRule ? Symbols.Attribute(check.Method!, Symbols.RuleAttribute) : null;
        Draft draft = Draft.Check(
            check.FailureCondition,
            isRule ? check.Method!.Name : "MustAsync",
            Symbols.NamedString(attribute, "Code"),
            Symbols.NamedString(attribute, "Message"),
            []);
        draft.IsAsync = true;
        draft.UsesInstance = check.UsesInstance;
        draft.Syntax = call;
        return draft;
    }

    private static int? MaxDegree(ParserContext context, FluentCall call, bool forEach, string memberPath)
    {
        if (!forEach)
        {
            context.Report(DiagnosticDescriptors.InParallelRequiresForEach, call.NameSyntax, memberPath);
            return null;
        }

        if (Symbols.Only(call.Arguments) is { RefKindKeyword.RawKind: 0 } argument
            && (argument.NameColon is null || argument.NameColon.Name.Identifier.ValueText == "maxDegree")
            && context.SemanticModel.GetConstantValue(argument.Expression, context.CancellationToken) is { HasValue: true, Value: int value }
            && value > 0)
        {
            return value;
        }

        SyntaxNode node = call.Arguments.Count == 1 ? call.Arguments[0] : call.Invocation.ArgumentList;
        context.Report(DiagnosticDescriptors.InvalidMaxDegree, node, DiagnosticFactory.Shorten(node));
        return null;
    }

    private static void ApplyRuleModifier(ParserContext context, FluentCall call, Draft? target)
    {
        if (target is null || target.Child is not null || target.IsCases)
        {
            context.Report(DiagnosticDescriptors.ModifierWithoutRule, call.NameSyntax, call.Name);
            return;
        }

        switch (call.Name)
        {
            case "WithMessage":
                target.WithMessage = ConstantString(context, call) ?? target.WithMessage;
                break;
            case "WithCode":
                target.WithCode = ConstantString(context, call) ?? target.WithCode;
                break;
            default:
                target.Severity = ConstantEnum(context, call, SeverityNames) is { } severity ? (SeverityKind)severity : target.Severity;
                break;
        }
    }

    private static string? ConstantString(ParserContext context, FluentCall call)
    {
        if (Symbols.Only(call.Arguments) is { NameColon: null } argument
            && context.SemanticModel.GetConstantValue(argument.Expression, context.CancellationToken) is { HasValue: true, Value: string text })
        {
            return text;
        }

        context.Report(DiagnosticDescriptors.ModifierArgumentMustBeConstant, call.Arguments.Count == 1 ? call.Arguments[0] : call.Invocation, call.Name);
        return null;
    }

    private static int? ConstantEnum(ParserContext context, FluentCall call, string[] names)
    {
        if (Symbols.Only(call.Arguments) is { NameColon: null } argument)
        {
            if (context.SemanticModel.GetConstantValue(argument.Expression, context.CancellationToken) is { HasValue: true, Value: int value }
                && value >= 0
                && value < names.Length)
            {
                return value;
            }

            if (argument.Expression is MemberAccessExpressionSyntax { Name.Identifier.ValueText: var name }
                && System.Array.IndexOf(names, name) is var index and >= 0)
            {
                return index;
            }
        }

        context.Report(DiagnosticDescriptors.ModifierArgumentMustBeConstant, call.Arguments.Count == 1 ? call.Arguments[0] : call.Invocation, call.Name);
        return null;
    }

    private static bool IsChainOption(string name) => name is "WithName" or "WithPath" or "Cascade" or "IncludeValue";

    private static string DefaultDisplayName(Selector selector, string? path) =>
        path is null
            ? selector.DisplayName
            : Symbols.NamedString(Symbols.Attribute(selector.Member, Symbols.Display), "Name") ?? PathNames.LastSegment(path) ?? selector.DisplayName;

    private static EquatableArray<string> Keys(string member, string type, string code) =>
        new([member + "_" + code + "_Error", type + "_" + code + "_Error", code + "_Error"]);

    private static CollectionKind Classify(ITypeSymbol type, bool values)
    {
        ITypeSymbol collection = Symbols.IsNullableValueType(type) ? ((INamedTypeSymbol)type).TypeArguments[0] : type;
        if (values)
        {
            return CollectionKind.MapValues;
        }

        if (Symbols.Is(collection, ProtoSymbols.RepeatedField))
        {
            return CollectionKind.Repeated;
        }

        if (Symbols.Is(collection, ProtoSymbols.MapField))
        {
            return CollectionKind.MapEntries;
        }

        if (collection is IArrayTypeSymbol { IsSZArray: true })
        {
            return CollectionKind.Array;
        }

        if (Symbols.Is(collection, Symbols.List))
        {
            return CollectionKind.List;
        }

        if (collection.TypeKind == TypeKind.Interface
            && collection.OriginalDefinition.SpecialType is SpecialType.System_Collections_Generic_IList_T or SpecialType.System_Collections_Generic_IReadOnlyList_T)
        {
            return CollectionKind.IndexedInterface;
        }

        return CollectionKind.Enumerable;
    }

    private sealed class Draft
    {
        public static Draft Dropped => new();

        public string? FailureCondition { get; private set; }

        public ChildModel? Child { get; private set; }

        public string? MethodName { get; private set; }

        public string? RuleCode { get; private set; }

        public string? RuleMessage { get; private set; }

        public List<RuleArgModel> Args { get; private set; } = [];

        public string? WithMessage { get; set; }

        public string? WithCode { get; set; }

        public SeverityKind Severity { get; set; }

        public string? ComparisonName { get; set; }

        public bool IsAsync { get; set; }

        public bool InlineSafe { get; private set; }

        public bool UsesInstance { get; set; }

        public FluentCall? Syntax { get; set; }

        public static Draft Check(string failureCondition, string methodName, string? code, string? message, List<RuleArgModel> args, bool inlineSafe = false) =>
            new() { FailureCondition = failureCondition, MethodName = methodName, RuleCode = code, RuleMessage = message, Args = args, InlineSafe = inlineSafe };

        public CaseSwitchModel? Cases { get; set; }

        public bool IsCases { get; private set; }

        public static Draft ForChild(ChildModel child) => new() { Child = child };

        public static Draft ForCases() => new() { IsCases = true };
    }
}
