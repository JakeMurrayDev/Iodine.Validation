using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Threading;
using Microsoft.CodeAnalysis;

namespace Iodine.Validation.Generator;

internal sealed class ParserContext
{
    private readonly ImmutableArray<DiagnosticModel>.Builder _diagnostics;
    private readonly ImmutableArray<StaticArgModel>.Builder _staticArgs;
    private readonly List<string> _setNames;

    public ParserContext(
        Compilation compilation,
        SemanticModel semanticModel,
        INamedTypeSymbol validator,
        ITypeSymbol modelType,
        ValidatorSettings settings,
        ImmutableArray<DiagnosticModel>.Builder diagnostics,
        CancellationToken cancellationToken)
    {
        Compilation = compilation;
        SemanticModel = semanticModel;
        Validator = validator;
        ModelType = modelType;
        Settings = settings;
        _diagnostics = diagnostics;
        _staticArgs = ImmutableArray.CreateBuilder<StaticArgModel>();
        _setNames = [];
        CancellationToken = cancellationToken;
    }

    private ParserContext(ParserContext parent, ITypeSymbol modelType, bool inChainCase)
    {
        Compilation = parent.Compilation;
        SemanticModel = parent.SemanticModel;
        Validator = parent.Validator;
        ModelType = modelType;
        Settings = parent.Settings;
        _diagnostics = parent._diagnostics;
        _staticArgs = parent._staticArgs;
        _setNames = parent._setNames;
        CancellationToken = parent.CancellationToken;
        InChainCase = inChainCase;
    }

    public Compilation Compilation { get; }

    public SemanticModel SemanticModel { get; }

    public INamedTypeSymbol Validator { get; }

    public ITypeSymbol ModelType { get; }

    public string ModelTypeName => ModelType.Name;

    public ValidatorSettings Settings { get; }

    public bool InChainCase { get; }

    public CancellationToken CancellationToken { get; }

    public ImmutableArray<StaticArgModel> StaticArgs => _staticArgs.ToImmutable();

    public ImmutableArray<string> SetNames => [.. _setNames];

    public void Report(DiagnosticDescriptor descriptor, SyntaxNode node, params string[] args) =>
        _diagnostics.Add(DiagnosticFactory.Create(descriptor, node.GetLocation(), args));

    public void Report(DiagnosticDescriptor descriptor, Location location, params string[] args) =>
        _diagnostics.Add(DiagnosticFactory.Create(descriptor, location, args));

    public string AddStaticArg(string type, string initializer)
    {
        string name = "__arg" + _staticArgs.Count.ToString(CultureInfo.InvariantCulture);
        _staticArgs.Add(new StaticArgModel(name, type, initializer));
        return name;
    }

    public int StaticArgCount => _staticArgs.Count;

    public void RemoveStaticArgsFrom(int count)
    {
        while (_staticArgs.Count > count)
        {
            _staticArgs.RemoveAt(_staticArgs.Count - 1);
        }
    }

    public ParserContext ForCase(ITypeSymbol caseType, bool inChainCase) => new(this, caseType, InChainCase || inChainCase);

    public void AddSetName(string name)
    {
        if (name != "Default" && !_setNames.Contains(name))
        {
            _setNames.Add(name);
        }
    }
}
