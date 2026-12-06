using System.Collections.Immutable;
using Microsoft.CodeAnalysis;

namespace Iodine.Validation.Generator;

internal static class RuleStubDiagnostics
{
    public static readonly DiagnosticDescriptor RuleMustBeStatic = Create(
        "IODINE0100",
        "Rule method must be static",
        "Rule method '{0}' must be static",
        "A [Rule] method is called directly from generated validators, so it must be a static method.");

    public static readonly DiagnosticDescriptor RuleMustReturnBool = Create(
        "IODINE0101",
        "Rule method must return bool or ValueTask<bool>",
        "Rule method '{0}' must return bool or ValueTask<bool>",
        "A [Rule] method returns true when the value is valid and false when it isn't; an async rule returns ValueTask<bool>.");

    public static readonly DiagnosticDescriptor RuleNeedsValueParameter = Create(
        "IODINE0102",
        "Rule method must have a value parameter",
        "Rule method '{0}' must declare the value to validate as its first parameter",
        "The first parameter of a [Rule] method is the value to validate; further parameters are rule arguments.");

    public static readonly DiagnosticDescriptor RuleClassMustBeStatic = Create(
        "IODINE0103",
        "Rule method must be declared in a static class",
        "Rule method '{0}' is declared in '{1}', which isn't a static class",
        "Builder methods for rules are generated as extension methods next to the rules, so rules live in static classes.");

    public static readonly DiagnosticDescriptor RuleClassMustBeTopLevel = Create(
        "IODINE0104",
        "Rule method must be declared in a top-level class",
        "Rule method '{0}' is declared in '{1}', which is nested in another type",
        "Builder methods for rules are generated as top-level extension classes, so rule classes can't be nested.");

    public static readonly DiagnosticDescriptor RuleClassMustNotBeGeneric = Create(
        "IODINE0105",
        "Rule method must be declared in a non-generic class",
        "Rule method '{0}' is declared in the generic class '{1}'",
        "Generated validators call rules as Class.Method(...), so the class can't have type parameters. Make the method generic instead.");

    public static readonly DiagnosticDescriptor RuleMustBeAccessible = Create(
        "IODINE0106",
        "Rule method must be public or internal",
        "Rule method '{0}' must be public or internal so that generated validators can call it",
        "Generated validators call rules directly, so a rule can't be private or protected.");

    public static readonly DiagnosticDescriptor RuleParameterByReference = Create(
        "IODINE0107",
        "Rule parameter must not be passed by reference",
        "Parameter '{1}' of rule method '{0}' must be passed by value or with 'in'",
        "Rules read their value and arguments without changing them, so 'ref' and 'out' parameters aren't allowed.");

    public static readonly DiagnosticDescriptor AsyncCheckNeedsCancellationToken = Create(
        "IODINE0108",
        "Async check must take a CancellationToken",
        "'{0}' returns ValueTask<bool>, so its last parameter must be a CancellationToken",
        "Async rules and MustAsync checks receive the token passed to ValidateAsync, so they can stop work that is no longer needed.");

    public static ImmutableArray<DiagnosticDescriptor> All { get; } =
    [
        RuleMustBeStatic,
        RuleMustReturnBool,
        RuleNeedsValueParameter,
        RuleClassMustBeStatic,
        RuleClassMustBeTopLevel,
        RuleClassMustNotBeGeneric,
        RuleMustBeAccessible,
        RuleParameterByReference,
        AsyncCheckNeedsCancellationToken,
    ];

    private static DiagnosticDescriptor Create(string id, string title, string message, string description) =>
        new(id, title, message, "Iodine.Validation", DiagnosticSeverity.Error, isEnabledByDefault: true, description: description);
}
