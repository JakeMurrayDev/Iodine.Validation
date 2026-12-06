using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace Iodine.Validation.Generator;

/// <summary>
/// Reports <c>Validate&lt;T&gt;()</c> endpoint filters for types that have no validator, which would fail on every request.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class EndpointValidationAnalyzer : DiagnosticAnalyzer
{
    internal static readonly DiagnosticDescriptor EndpointTypeHasNoValidator = new(
        "IODINE0180",
        "Validated endpoint type has no validator",
        "Validate<{0}>() needs a validator for '{0}', but no type implements IValidator<{0}>",
        "Iodine.Validation",
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "The Validate<T>() endpoint filter resolves IValidator<T> for each request. Without a validator the request fails instead of being validated.");

    private const string EndpointExtensionsName = "Microsoft.AspNetCore.Builder.IodineEndpointConventionBuilderExtensions";
    private const string ValidatorInterfaceName = "Iodine.Validation.IValidator`1";
    private const string ValidatorBaseName = "Iodine.Validation.Validator`1";
    private const string RuntimeAssemblyName = "Iodine.Validation";

    /// <inheritdoc/>
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [EndpointTypeHasNoValidator];

    /// <inheritdoc/>
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(static start =>
        {
            INamedTypeSymbol? extensions = start.Compilation.GetTypeByMetadataName(EndpointExtensionsName);
            INamedTypeSymbol? validatorInterface = start.Compilation.GetTypeByMetadataName(ValidatorInterfaceName);
            if (extensions is null || validatorInterface is null)
            {
                return;
            }

            INamedTypeSymbol? validatorBase = start.Compilation.GetTypeByMetadataName(ValidatorBaseName);
            var models = new Lazy<HashSet<ITypeSymbol>>(
                () => ValidatedModels(start.Compilation, validatorInterface, validatorBase, start.CancellationToken),
                LazyThreadSafetyMode.ExecutionAndPublication);

            start.RegisterOperationAction(
                operation => Analyze(operation, extensions, models),
                OperationKind.Invocation);
        });
    }

    private static void Analyze(OperationAnalysisContext context, INamedTypeSymbol extensions, Lazy<HashSet<ITypeSymbol>> models)
    {
        IMethodSymbol method = ((IInvocationOperation)context.Operation).TargetMethod;
        if (method.Name != "Validate"
            || method.TypeArguments.Length != 1
            || !SymbolEqualityComparer.Default.Equals(method.ContainingType, extensions))
        {
            return;
        }

        ITypeSymbol model = method.TypeArguments[0];
        if (model.TypeKind == TypeKind.TypeParameter || model.TypeKind == TypeKind.Error)
        {
            return;
        }

        if (models.Value.Contains(model) || models.Value.Contains(model.OriginalDefinition))
        {
            return;
        }

        string name = model.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat);
        context.ReportDiagnostic(Diagnostic.Create(EndpointTypeHasNoValidator, context.Operation.Syntax.GetLocation(), name));
    }

    private static HashSet<ITypeSymbol> ValidatedModels(
        Compilation compilation,
        INamedTypeSymbol validatorInterface,
        INamedTypeSymbol? validatorBase,
        CancellationToken cancellationToken)
    {
        var models = new HashSet<ITypeSymbol>(SymbolEqualityComparer.Default);
        Collect(compilation.Assembly.GlobalNamespace, models, validatorInterface, validatorBase, cancellationToken);

        foreach (IAssemblySymbol assembly in compilation.SourceModule.ReferencedAssemblySymbols)
        {
            if (ReferencesRuntime(assembly))
            {
                Collect(assembly.GlobalNamespace, models, validatorInterface, validatorBase, cancellationToken);
            }
        }

        return models;
    }

    private static bool ReferencesRuntime(IAssemblySymbol assembly)
    {
        foreach (IModuleSymbol module in assembly.Modules)
        {
            foreach (AssemblyIdentity reference in module.ReferencedAssemblies)
            {
                if (reference.Name == RuntimeAssemblyName)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static void Collect(
        INamespaceOrTypeSymbol container,
        HashSet<ITypeSymbol> models,
        INamedTypeSymbol validatorInterface,
        INamedTypeSymbol? validatorBase,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        foreach (ISymbol member in container.GetMembers())
        {
            if (member is INamespaceSymbol ns)
            {
                Collect(ns, models, validatorInterface, validatorBase, cancellationToken);
            }
            else if (member is INamedTypeSymbol type)
            {
                AddModels(type, models, validatorInterface, validatorBase);
                Collect(type, models, validatorInterface, validatorBase, cancellationToken);
            }
        }
    }

    private static void AddModels(INamedTypeSymbol type, HashSet<ITypeSymbol> models, INamedTypeSymbol validatorInterface, INamedTypeSymbol? validatorBase)
    {
        foreach (INamedTypeSymbol implemented in type.AllInterfaces)
        {
            if (SymbolEqualityComparer.Default.Equals(implemented.OriginalDefinition, validatorInterface))
            {
                AddModel(implemented.TypeArguments[0], models);
            }
        }

        for (INamedTypeSymbol? current = type.BaseType; current is not null; current = current.BaseType)
        {
            if (validatorBase is not null && SymbolEqualityComparer.Default.Equals(current.OriginalDefinition, validatorBase))
            {
                AddModel(current.TypeArguments[0], models);
            }
        }
    }

    private static void AddModel(ITypeSymbol model, HashSet<ITypeSymbol> models)
    {
        models.Add(model);
        models.Add(model.OriginalDefinition);
    }
}
