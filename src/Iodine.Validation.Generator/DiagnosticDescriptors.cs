using System;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;

namespace Iodine.Validation.Generator;

internal static class DiagnosticDescriptors
{
    private const string Category = "Iodine.Validation";

    public static readonly DiagnosticDescriptor ValidatorMustBePartial = Error(
        "IODINE0001",
        "Validator must be partial",
        "'{0}' must be declared partial so the generator can implement the validator",
        "A validator and every type that contains it must be declared partial, because the generator adds members to them.");

    public static readonly DiagnosticDescriptor ValidatorMustBeSealed = Error(
        "IODINE0002",
        "Validator must be sealed",
        "Validator '{0}' must be sealed",
        "Validators are sealed so generated validation methods can be non-virtual.");

    public static readonly DiagnosticDescriptor ValidatorMustDeriveFromValidator = Error(
        "IODINE0003",
        "Validator must derive from Validator<T>",
        "Validator '{0}' must derive from Iodine.Validation.Validator<T>",
        "A [Validator] class must derive from Validator<T>, which names the type it validates.");

    public static readonly DiagnosticDescriptor MissingRulesMethod = Error(
        "IODINE0004",
        "Validator has no Rules method",
        "Validator '{0}' must declare 'void Rules(RuleSet<{1}> r)' (optionally static)",
        "Every validator declares its rules in a static or instance Rules method.");

    public static readonly DiagnosticDescriptor InvalidRulesSignature = Error(
        "IODINE0005",
        "Rules method has an invalid signature",
        "The Rules method of '{0}' must be declared 'void Rules(RuleSet<{1}> r)' (optionally static)",
        "The Rules method must be non-generic, return void and take a single RuleSet<T> parameter for the validated type.");

    public static readonly DiagnosticDescriptor DuplicateRulesMethod = Error(
        "IODINE0006",
        "Validator has more than one Rules method",
        "Validator '{0}' declares more than one Rules method",
        "A validator declares exactly one Rules method. Only the first one is read.");

    public static readonly DiagnosticDescriptor ValidatedTypeIsMutable = new(
        "IODINE0007",
        "Validated type has public setters",
        "'{0}' has a public setter for '{1}', so Validated<{0}> doesn't prove the value is still valid after it changes",
        Category,
        DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: "Validated<T> is only as strong as the immutability of T.");

    public static readonly DiagnosticDescriptor UnsupportedStatement = Error(
        "IODINE0010",
        "Statement not allowed in Rules",
        "Rules may contain only calls on the rule set; '{0}' isn't allowed",
        "Rules is a compile-time specification. Use When, Unless and RuleSet for branching and Include for reuse.");

    public static readonly DiagnosticDescriptor NotARuleSetCall = Error(
        "IODINE0011",
        "Expression is not a call on the rule set",
        "Expected a call such as RuleFor, RuleForEach, Must, When, Unless, RuleSet or Include on '{1}', but found '{0}'",
        "Every statement in Rules must be a call on the rule set parameter or on the parameter of an enclosing When, Unless or RuleSet block.");

    public static readonly DiagnosticDescriptor RuleBlockMustBeLambda = Error(
        "IODINE0012",
        "Rule block must be a lambda",
        "The rules argument of '{0}' must be a lambda with one parameter, such as 'r => r.RuleFor(x => x.Name).NotEmpty()'",
        "When, Unless and RuleSet take their rules as a lambda whose body is read like the body of Rules.");

    public static readonly DiagnosticDescriptor EmptyRuleChain = new(
        "IODINE0013",
        "Rule chain has no rules",
        "The rule chain for '{0}' has no rules",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "A RuleFor or RuleForEach chain without rules validates nothing.");

    public static readonly DiagnosticDescriptor InvalidSelector = Error(
        "IODINE0020",
        "Invalid selector",
        "A selector must be a lambda that reads members of its parameter, such as 'x => x.Address.City'; '{0}' isn't supported",
        "Selectors are member-access chains on the lambda parameter. Method calls, indexers and other expressions aren't supported.");

    public static readonly DiagnosticDescriptor UnknownRule = Error(
        "IODINE0030",
        "Unknown rule",
        "'{0}' isn't a [Rule] method that accepts a value of type '{1}' with {2} argument(s)",
        "Every rule in a chain must resolve to a static [Rule] method whose first parameter accepts the chain's value.");

    public static readonly DiagnosticDescriptor EnumNameNeedsEnumType = Error(
        "IODINE0032",
        "IsEnumName needs typeof an enumeration",
        "The enumeration argument of IsEnumName must be 'typeof(E)' for an enumeration type E; '{0}' isn't",
        "The generator reads the enumeration type at compile time and checks names with the allocation-free Enum.TryParse<E>, so the type must be written as typeof(E).");

    public static readonly DiagnosticDescriptor UnsupportedRuleArgument = Error(
        "IODINE0031",
        "Unsupported rule argument",
        "The argument '{0}' must be a constant, a static member or a selector lambda",
        "Rule arguments are read at compile time: a constant, a static field, property or parameterless method, or a selector such as 'x => x.Start'.");

    public static readonly DiagnosticDescriptor LambdaMustHaveExpressionBody = Error(
        "IODINE0040",
        "Lambda must have an expression body",
        "The lambda passed to '{0}' must have an expression body because it is inlined into generated code",
        "Lambdas in Rules are inlined, so they must be single expressions.");

    public static readonly DiagnosticDescriptor LambdaCapturesVariable = Error(
        "IODINE0041",
        "Lambda captures a variable",
        "The lambda uses '{0}', which has no value because Rules never runs",
        "Inlined lambdas may use only their own parameters, constants, static members and members of the validator.");

    public static readonly DiagnosticDescriptor InvalidPredicate = Error(
        "IODINE0042",
        "Invalid predicate",
        "The argument of '{0}' must be a lambda or a method group of a static method or a validator method that returns bool and takes {1} parameter(s)",
        "Must, When and Unless take a capture-free lambda or a method group; the generator emits a direct call or inlines the lambda.");

    public static readonly DiagnosticDescriptor ConditionAfterRule = Error(
        "IODINE0043",
        "Condition must precede the rules of the chain",
        "'{0}' must come before the rules of the chain",
        "A chain-level When or Unless applies to the whole chain, so it must come first.");

    public static readonly DiagnosticDescriptor ModifierArgumentMustBeConstant = Error(
        "IODINE0044",
        "Modifier argument must be a constant",
        "The argument of '{0}' must be a constant",
        "WithMessage, WithCode, WithSeverity, WithName, WithPath and Cascade are baked into generated code, so their arguments must be constants.");

    public static readonly DiagnosticDescriptor ModifierWithoutRule = Error(
        "IODINE0045",
        "Modifier doesn't follow a rule",
        "'{0}' must directly follow a rule that it modifies",
        "WithMessage, WithCode and WithSeverity modify the rule before them, which can't be a child validator.");

    public static readonly DiagnosticDescriptor InvalidRuleSetName = Error(
        "IODINE0050",
        "Invalid rule set",
        "The rule set must be a single member of the generated Sets enumeration, such as 'Sets.Create'; '{0}' isn't supported",
        "Rule set names are read from syntax because the Sets enumeration is generated from them.");

    public static readonly DiagnosticDescriptor NotAValidator = Error(
        "IODINE0060",
        "Type is not a validator",
        "'{0}' isn't a [Validator] class",
        "SetValidator and Include compose classes declared with [Validator], in this project or in a referenced assembly built with the Iodine.Validation generator.");

    public static readonly DiagnosticDescriptor ValidatorTypeMismatch = Error(
        "IODINE0061",
        "Validator validates a different type",
        "'{0}' validates '{1}', which doesn't accept a value of type '{2}'",
        "A child validator must validate the member type; an included validator must validate T or a base type or interface of T.");

    public static readonly DiagnosticDescriptor ValidatorNotResolvable = Error(
        "IODINE0062",
        "Validator can't be resolved",
        "'{0}' has constructor dependencies; add a field, property or constructor parameter of type '{0}' to '{1}'",
        "A validator without dependencies is used through its static Instance; otherwise the parent must hold one.");

    public static readonly DiagnosticDescriptor IncludeCycle = Error(
        "IODINE0063",
        "Include cycle",
        "Including '{0}' creates a cycle: {1}",
        "Validators can't include each other in a cycle.");

    public static readonly DiagnosticDescriptor ValidationAttributeNotLowered = Warning(
        "IODINE0140",
        "Validation attribute isn't lowered",
        "Validation attribute '{0}' on '{1}' isn't lowered to a rule and won't be checked; express it with Must(...)",
        "IncludeDataAnnotations lowers only the built-in DataAnnotations attributes it knows. Custom ValidationAttribute subclasses and other built-in attributes would need reflection and a ValidationContext at runtime, so they're not checked.");

    public static readonly DiagnosticDescriptor ValidatableObjectNotCalled = Warning(
        "IODINE0141",
        "IValidatableObject isn't called",
        "'{0}' implements IValidatableObject, but IncludeDataAnnotations doesn't call its Validate method; express the check with r.Must(...)",
        "IValidatableObject.Validate needs a ValidationContext and allocates its results, so IncludeDataAnnotations doesn't call it.");

    public static readonly DiagnosticDescriptor DataAnnotationNotLowerable = Warning(
        "IODINE0142",
        "Validation attribute can't be lowered",
        "'[{0}]' on '{1}' can't be lowered and won't be checked: {2}",
        "A supported DataAnnotations attribute is applied to a member whose type, or with arguments, that no built-in rule can check.");

    public static readonly DiagnosticDescriptor NoDataAnnotations = Warning(
        "IODINE0143",
        "No DataAnnotations to lower",
        "IncludeDataAnnotations lowers no rules because the members of '{0}' have no DataAnnotations validation attributes",
        "IncludeDataAnnotations was called for a type without validation attributes on its members, so it has no effect.");

    public static readonly DiagnosticDescriptor ErrorMessagePlaceholderNotMapped = Warning(
        "IODINE0144",
        "ErrorMessage placeholder has no equivalent",
        "The ErrorMessage of '[{0}]' on '{1}' uses the placeholder '{2}', which the lowered rule has no value for",
        "Numbered placeholders in a DataAnnotations ErrorMessage are translated to named rule arguments. A placeholder the attribute doesn't define is kept as written.");
    public static readonly DiagnosticDescriptor CaseNotAUnionCase = Error(
        "IODINE0120",
        "Case type is not a case of the union",
        "'{0}' is not a case type of union '{1}', whose cases are {2}",
        "A Case<T> block on a union must name one of the union's case types: the parameter types of its public single-parameter constructors.");

    public static readonly DiagnosticDescriptor CaseNotDerived = Error(
        "IODINE0121",
        "Case type doesn't derive from the value type",
        "'{0}' doesn't derive from or implement '{1}', so Case<{0}> can never match",
        "A Case<T> block on a class hierarchy must name a type that derives from or implements the validated type.");

    public static readonly DiagnosticDescriptor DuplicateCase = Error(
        "IODINE0122",
        "Duplicate case",
        "'{0}' already has a Case block in this switch",
        "Each type can have at most one Case block in a switch.");

    public static readonly DiagnosticDescriptor UnreachableCase = Error(
        "IODINE0123",
        "Unreachable case",
        "Case<{0}> never runs because Case<{1}> above it matches every '{0}'",
        "Cases are tested in order and at most one runs, so a case after a case for one of its base types never runs.");

    public static readonly DiagnosticDescriptor MissingUnionCases = new(
        "IODINE0124",
        "Union cases without a Case block",
        "The Case blocks for union '{0}' don't handle {1}",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Every case type of a union needs a Case block. Acknowledge a case that needs no rules with .Case<T>(_ => { }).");

    public static readonly DiagnosticDescriptor CasesNotContiguous = Error(
        "IODINE0125",
        "Case blocks are not consecutive",
        "This Case block is separated from the Case blocks above it; put all Case blocks of a switch together",
        "Consecutive Case blocks form one switch in which at most one case runs, so a switch's Case blocks must be written together.");

    public static readonly DiagnosticDescriptor RuleSetInChainCase = Error(
        "IODINE0126",
        "RuleSet inside a Case block of a rule chain",
        "A RuleSet block can't appear inside a Case block of a rule chain; put the whole rule chain inside the RuleSet block",
        "A rule chain belongs to a single rule set, so the Case blocks of a chain can't declare rule sets of their own.");
    public static readonly DiagnosticDescriptor OneOfCasesNotHandled = new(
        "IODINE0160",
        "OneOf doesn't handle every case",
        "OneOf doesn't handle the cases {0} of '{1}'; add When for them or Otherwise",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "A OneOf declares rules per case. Every case except the None case of a protobuf oneof is handled by When, or the rest are covered by Otherwise, so a new case can't be skipped silently.");

    public static readonly DiagnosticDescriptor DuplicateOneOfCase = Error(
        "IODINE0161",
        "OneOf handles a case twice",
        "OneOf handles the case '{0}' more than once",
        "Each case of a OneOf has one When. Put all of a case's rules in that block.");

    public static readonly DiagnosticDescriptor ProtoFieldWithoutPresence = new(
        "IODINE0162",
        "NotNull on a protobuf field without presence",
        "'{0}' is a protobuf field without presence, so NotNull() always passes; use NotEmpty(), or declare the field optional",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Protobuf scalar, string, bytes, repeated and map fields without presence are never null: an unset field reads as its default value.");

    public static readonly DiagnosticDescriptor OneOfCaseMustBeConstant = Error(
        "IODINE0163",
        "OneOf case must be a constant",
        "The case of When must be a member of '{0}', such as 'Order.PaymentOneofCase.Card'",
        "OneOf cases are lowered to comparisons at compile time, so each case is a named member of the case enumeration.");

    public static readonly DiagnosticDescriptor OneOfOtherwiseNotLast = Error(
        "IODINE0164",
        "Otherwise must be the last call of OneOf",
        "Otherwise must be the last call of OneOf and appear once",
        "Otherwise covers the cases that no When handles, so it follows every When.");
    public static readonly DiagnosticDescriptor MustAsyncCheckIsSync = Error(
        "IODINE0109",
        "MustAsync check isn't async",
        "'{0}' returns bool; use Must for a synchronous check",
        "MustAsync takes a check that returns ValueTask<bool>. A synchronous check belongs in Must, so the validator doesn't become async without need.");

    public static readonly DiagnosticDescriptor MustCheckIsAsync = Error(
        "IODINE0110",
        "Must check is async",
        "'{0}' returns ValueTask<bool>; use MustAsync for an async check",
        "Must takes a check that returns bool. An async check belongs in MustAsync, which awaits it and passes the cancellation token.");

    public static readonly DiagnosticDescriptor ParallelBlockStatement = Error(
        "IODINE0111",
        "Statement not allowed in a parallel block",
        "A parallel block may contain only RuleFor, RuleForEach and RuleForEachValue chains; '{0}' isn't allowed",
        "The chains of a parallel block start together. Put conditions, rule sets, includes and object-level rules outside the block.");

    public static readonly DiagnosticDescriptor ParallelWithoutAsyncRules = new(
        "IODINE0112",
        "Parallel execution has no async rules",
        "'{0}' runs async rules in parallel, but it has no async rules or child validators",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Parallel execution only changes how async rules run, so it has no effect without them.");

    public static readonly DiagnosticDescriptor InParallelRequiresForEach = Error(
        "IODINE0113",
        "InParallel requires RuleForEach",
        "InParallel applies to the elements of a RuleForEach chain, but '{0}' is a RuleFor chain",
        "InParallel validates the elements of a collection concurrently, so it needs a RuleForEach chain.");

    public static readonly DiagnosticDescriptor InvalidMaxDegree = Error(
        "IODINE0114",
        "InParallel needs a positive constant",
        "The argument of InParallel must be a positive constant; '{0}' isn't",
        "The most elements pending at once is fixed at compile time, so it must be a constant greater than zero.");

    public static readonly DiagnosticDescriptor EvenIfInvalidWithoutAsyncRules = new(
        "IODINE0115",
        "EvenIfInvalid on a chain without async rules",
        "EvenIfInvalid has no effect because the chain for '{0}' has no async rules",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "EvenIfInvalid lets a chain's own async rules run on input that is already invalid. Rules that aren't async always run, and child validators decide for their own rules.");

    public static readonly DiagnosticDescriptor ParallelSharedDatabase = new(
        "IODINE0116",
        "Parallel async rules may share a database context",
        "'{0}' runs in parallel and can use '{1}', which isn't safe to use concurrently",
        Category,
        DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: "A database context or connection doesn't support concurrent operations. Run rules that use it sequentially.");

    public static readonly DiagnosticDescriptor AsyncObjectRule = Error(
        "IODINE0117",
        "Object-level rules can't be async",
        "'{0}' is an async object-level rule, which isn't supported; put the async check on a property with RuleFor(...).MustAsync",
        "Object-level rules run after every property rule and are synchronous. Async checks belong to rule chains.");

    private static readonly ImmutableArray<DiagnosticDescriptor> Own =
    [
        ValidatorMustBePartial,
        ValidatorMustBeSealed,
        ValidatorMustDeriveFromValidator,
        MissingRulesMethod,
        InvalidRulesSignature,
        DuplicateRulesMethod,
        ValidatedTypeIsMutable,
        UnsupportedStatement,
        NotARuleSetCall,
        RuleBlockMustBeLambda,
        EmptyRuleChain,
        InvalidSelector,
        UnknownRule,
        EnumNameNeedsEnumType,
        UnsupportedRuleArgument,
        LambdaMustHaveExpressionBody,
        LambdaCapturesVariable,
        InvalidPredicate,
        ConditionAfterRule,
        ModifierArgumentMustBeConstant,
        ModifierWithoutRule,
        InvalidRuleSetName,
        NotAValidator,
        ValidatorTypeMismatch,
        ValidatorNotResolvable,
        IncludeCycle,
        ValidationAttributeNotLowered,
        ValidatableObjectNotCalled,
        DataAnnotationNotLowerable,
        NoDataAnnotations,
        ErrorMessagePlaceholderNotMapped,
        CaseNotAUnionCase,
        CaseNotDerived,
        DuplicateCase,
        UnreachableCase,
        MissingUnionCases,
        CasesNotContiguous,
        RuleSetInChainCase,
        OneOfCasesNotHandled,
        DuplicateOneOfCase,
        ProtoFieldWithoutPresence,
        OneOfCaseMustBeConstant,
        OneOfOtherwiseNotLast,
        MustAsyncCheckIsSync,
        MustCheckIsAsync,
        ParallelBlockStatement,
        ParallelWithoutAsyncRules,
        InParallelRequiresForEach,
        InvalidMaxDegree,
        EvenIfInvalidWithoutAsyncRules,
        ParallelSharedDatabase,
        AsyncObjectRule,
    ];

    public static ImmutableArray<DiagnosticDescriptor> All => Own;

    public static DiagnosticDescriptor Get(string id)
    {
        foreach (DiagnosticDescriptor descriptor in Own)
        {
            if (descriptor.Id == id)
            {
                return descriptor;
            }
        }

        foreach (DiagnosticDescriptor descriptor in RuleStubDiagnostics.All)
        {
            if (descriptor.Id == id)
            {
                return descriptor;
            }
        }

        throw new ArgumentOutOfRangeException(nameof(id), id, "Unknown diagnostic id.");
    }

    private static DiagnosticDescriptor Error(string id, string title, string message, string description) =>
        new(id, title, message, Category, DiagnosticSeverity.Error, isEnabledByDefault: true, description: description);

    private static DiagnosticDescriptor Warning(string id, string title, string message, string description) =>
        new(id, title, message, Category, DiagnosticSeverity.Warning, isEnabledByDefault: true, description: description);
}
