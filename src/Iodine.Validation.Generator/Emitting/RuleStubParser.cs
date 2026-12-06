using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;

namespace Iodine.Validation.Generator;

internal static class RuleStubParser
{
    private static readonly SymbolDisplayFormat TypeFormat = SymbolDisplayFormat.FullyQualifiedFormat
        .AddMiscellaneousOptions(SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier);

    public static RuleStubModel Parse(GeneratorAttributeSyntaxContext context, CancellationToken cancellationToken) =>
        Parse((IMethodSymbol)context.TargetSymbol, cancellationToken);

    public static RuleStubModel Parse(IMethodSymbol method, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        INamedTypeSymbol type = method.ContainingType;
        Location location = method.Locations.FirstOrDefault() ?? Location.None;
        var diagnostics = new List<DiagnosticModel>();
        void Report(DiagnosticDescriptor descriptor, params string[] args) => diagnostics.Add(CreateDiagnostic(descriptor, location, args));

        if (!method.IsStatic)
        {
            Report(RuleStubDiagnostics.RuleMustBeStatic, method.Name);
        }

        bool isAsync = Symbols.IsAsyncCheck(method.ReturnType);
        if (method.ReturnType.SpecialType != SpecialType.System_Boolean && !isAsync)
        {
            Report(RuleStubDiagnostics.RuleMustReturnBool, method.Name);
        }

        if (isAsync && !Symbols.TakesCancellationToken(method))
        {
            Report(RuleStubDiagnostics.AsyncCheckNeedsCancellationToken, method.Name);
        }

        int ruleParameters = isAsync && Symbols.TakesCancellationToken(method) ? method.Parameters.Length - 1 : method.Parameters.Length;
        if (ruleParameters == 0)
        {
            Report(RuleStubDiagnostics.RuleNeedsValueParameter, method.Name);
        }

        if (!type.IsStatic)
        {
            Report(RuleStubDiagnostics.RuleClassMustBeStatic, method.Name, type.Name);
        }

        if (type.ContainingType is not null)
        {
            Report(RuleStubDiagnostics.RuleClassMustBeTopLevel, method.Name, type.Name);
        }

        if (type.IsGenericType)
        {
            Report(RuleStubDiagnostics.RuleClassMustNotBeGeneric, method.Name, type.Name);
        }

        if (method.DeclaredAccessibility is not (Accessibility.Public or Accessibility.Internal))
        {
            Report(RuleStubDiagnostics.RuleMustBeAccessible, method.Name);
        }

        foreach (IParameterSymbol parameter in method.Parameters)
        {
            if (parameter.RefKind is not (RefKind.None or RefKind.In))
            {
                diagnostics.Add(CreateDiagnostic(RuleStubDiagnostics.RuleParameterByReference, parameter.Locations.FirstOrDefault() ?? location, [method.Name, parameter.Name]));
            }
        }

        return new RuleStubModel(
            Namespace: type.ContainingNamespace.IsGlobalNamespace ? null : type.ContainingNamespace.ToDisplayString(),
            ContainingType: type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            ContainingTypeName: type.Name,
            IsPublic: type.DeclaredAccessibility == Accessibility.Public && method.DeclaredAccessibility == Accessibility.Public,
            MethodName: method.Name,
            TypeParameters: new EquatableArray<string>(method.TypeParameters.Select(static p => p.Name).ToImmutableArray()),
            Constraints: new EquatableArray<string>(method.TypeParameters.Select(Constraint).Where(static c => c is not null).Select(static c => c!).ToImmutableArray()),
            ValueType: ruleParameters == 0 ? "" : DisplayType(method.Parameters[0].Type),
            Parameters: new EquatableArray<RuleParameterModel>(method.Parameters.Take(ruleParameters).Skip(1).Select(static p => new RuleParameterModel(p.Name, DisplayType(p.Type))).ToImmutableArray()),
            Diagnostics: new EquatableArray<DiagnosticModel>(diagnostics.ToImmutableArray()));
    }

    private static string DisplayType(ITypeSymbol type) =>
        type is INamedTypeSymbol { IsGenericType: true } named
            && named.ConstructedFrom.ToDisplayString() == "System.ReadOnlySpan<T>"
            && named.TypeArguments[0].SpecialType == SpecialType.System_Char
            ? "string"
            : type.ToDisplayString(TypeFormat);

    private static string? Constraint(ITypeParameterSymbol parameter)
    {
        var parts = new List<string>();
        if (parameter.HasReferenceTypeConstraint)
        {
            parts.Add(parameter.ReferenceTypeConstraintNullableAnnotation == NullableAnnotation.Annotated ? "class?" : "class");
        }
        else if (parameter.HasUnmanagedTypeConstraint)
        {
            parts.Add("unmanaged");
        }
        else if (parameter.HasValueTypeConstraint)
        {
            parts.Add("struct");
        }
        else if (parameter.HasNotNullConstraint)
        {
            parts.Add("notnull");
        }

        parts.AddRange(parameter.ConstraintTypes.Select(static t => t.ToDisplayString(TypeFormat)));

        if (parameter.HasConstructorConstraint)
        {
            parts.Add("new()");
        }

        if (parameter.AllowsRefLikeType)
        {
            parts.Add("allows ref struct");
        }

        return parts.Count == 0 ? null : "where " + parameter.Name + " : " + string.Join(", ", parts);
    }

    private static DiagnosticModel CreateDiagnostic(DiagnosticDescriptor descriptor, Location location, string[] args) =>
        new(
            descriptor.Id,
            location.SourceTree?.FilePath ?? "",
            location.SourceSpan,
            location.GetLineSpan().Span,
            new EquatableArray<string>(args.ToImmutableArray()));
}
