using System.Collections.Immutable;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Iodine.Validation.Generator;

/// <summary>
/// Generates validation code for classes marked with <c>[Validator]</c>, and builder stubs for methods marked with <c>[Rule]</c>.
/// </summary>
[Generator(LanguageNames.CSharp)]
public sealed class ValidatorGenerator : IIncrementalGenerator
{
    private const string ValidatorAttributeName = "Iodine.Validation.ValidatorAttribute";
    private const string RuleAttributeName = "Iodine.Validation.RuleAttribute";
    private const string ServiceCollectionName = "Microsoft.Extensions.DependencyInjection.IServiceCollection";
    private const string AspNetCoreExtensionsName = "Microsoft.Extensions.DependencyInjection.IodineAspNetCoreServiceCollectionExtensions";

    /// <inheritdoc/>
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        IncrementalValuesProvider<ValidatorModel> validators = context.SyntaxProvider
            .ForAttributeWithMetadataName(
                ValidatorAttributeName,
                predicate: static (node, _) => node is ClassDeclarationSyntax,
                transform: static (ctx, ct) => RulesParser.Parse(ctx, ct))
            .WithTrackingName(TrackingNames.Validators);

        IncrementalValueProvider<EquatableArray<string>> asyncValidators = validators
            .Select(static (v, _) => AsyncShape.Node(v))
            .Collect()
            .Select(static (nodes, _) => AsyncShape.Solve(nodes))
            .WithTrackingName(TrackingNames.AsyncValidators);

        IncrementalValueProvider<EquatableArray<ValidatorModel>> inlineableValidators = validators
            .Where(static v => ValidatorEmitter.CanInlineAsChild(v))
            .Collect()
            .Select(static (items, _) => new EquatableArray<ValidatorModel>(items));

        context.RegisterSourceOutput(validators, static (spc, model) => DiagnosticReporter.Report(spc, model.Diagnostics));

        context.RegisterSourceOutput(validators.Combine(asyncValidators).Combine(inlineableValidators), static (spc, input) =>
        {
            string? source = ValidatorEmitter.Emit(input.Left.Left, input.Left.Right, input.Right);
            if (source is not null)
            {
                spc.AddSource(input.Left.Left.HintName, SourceText.From(source, Encoding.UTF8));
            }
        });

        IncrementalValuesProvider<RuleStubModel> stubs = context.SyntaxProvider
            .ForAttributeWithMetadataName(
                RuleAttributeName,
                predicate: static (node, _) => node is MethodDeclarationSyntax,
                transform: static (ctx, ct) => RuleStubParser.Parse(ctx, ct))
            .WithTrackingName(TrackingNames.RuleStubs);

        context.RegisterSourceOutput(stubs.Collect(), static (spc, models) =>
        {
            foreach (RuleStubModel model in models)
            {
                DiagnosticReporter.Report(spc, model.Diagnostics);
            }

            foreach ((string hintName, string source) in RuleStubEmitter.Emit(models))
            {
                spc.AddSource(hintName, SourceText.From(source, Encoding.UTF8));
            }
        });

        IncrementalValueProvider<bool> hasDependencyInjection = context.CompilationProvider
            .Select(static (compilation, _) => compilation.GetTypeByMetadataName(ServiceCollectionName) is not null)
            .WithTrackingName(TrackingNames.DependencyInjection);

        IncrementalValueProvider<ImmutableArray<RegistrationModel>> registrations = validators
            .Where(static v => v.ModelType is not null && !v.IsGeneric)
            .Combine(asyncValidators)
            .Select(static (input, _) => new RegistrationModel(
                input.Left.FullyQualifiedName,
                input.Left.ModelType!,
                input.Left.Lifetime,
                input.Right.AsImmutableArray().Contains(input.Left.FullyQualifiedName)))
            .Collect();

        IncrementalValueProvider<bool> hasAspNetCore = context.CompilationProvider
            .Select(static (compilation, _) => compilation.GetTypeByMetadataName(AspNetCoreExtensionsName) is not null)
            .WithTrackingName(TrackingNames.AspNetCore);

        context.RegisterSourceOutput(registrations.Combine(hasDependencyInjection).Combine(hasAspNetCore), static (spc, input) =>
        {
            if (input.Left.Right && !input.Left.Left.IsEmpty)
            {
                spc.AddSource(
                    "IodineValidators.DependencyInjection.g.cs",
                    SourceText.From(DependencyInjectionEmitter.Emit(input.Left.Left, input.Right), Encoding.UTF8));
            }
        });
    }
}

/// <summary>
/// Provides the tracking names of the generator's incremental steps.
/// </summary>
public static class TrackingNames
{
    /// <summary>
    /// The step that parses validators.
    /// </summary>
    public const string Validators = nameof(Validators);

    /// <summary>
    /// The step that parses rule methods for builder stubs.
    /// </summary>
    public const string RuleStubs = nameof(RuleStubs);

    /// <summary>
    /// The step that detects Microsoft.Extensions.DependencyInjection.
    /// </summary>
    public const string DependencyInjection = nameof(DependencyInjection);

    /// <summary>
    /// The step that detects Iodine.Validation.AspNetCore.
    /// </summary>
    public const string AspNetCore = nameof(AspNetCore);

    /// <summary>
    /// The step that finds the validators that are async, directly or through the validators they compose.
    /// </summary>
    public const string AsyncValidators = nameof(AsyncValidators);
}
