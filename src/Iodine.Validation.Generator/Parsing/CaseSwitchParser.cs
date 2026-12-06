using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Iodine.Validation.Generator;

internal sealed class CaseSwitchParser
{
    public const string UnionAttribute = "System.Runtime.CompilerServices.UnionAttribute";
    public const string UnionInterface = "System.Runtime.CompilerServices.IUnion";

    private readonly ParserContext _context;
    private readonly ITypeSymbol _target;
    private readonly ImmutableArray<ITypeSymbol> _unionCases;
    private readonly bool _isUnion;
    private readonly bool _unwrapNull;
    private readonly bool _inChain;
    private readonly List<ITypeSymbol> _seen = [];
    private readonly ImmutableArray<CaseModel>.Builder _cases = ImmutableArray.CreateBuilder<CaseModel>();
    private FluentCall? _first;

    public CaseSwitchParser(ParserContext context, ITypeSymbol valueType, bool inChain)
    {
        _context = context;
        _inChain = inChain;
        _target = Symbols.IsNullableValueType(valueType) ? ((INamedTypeSymbol)valueType).TypeArguments[0] : valueType;
        _isUnion = IsUnion(_target);
        _unionCases = _isUnion ? UnionCases(_target) : [];
        _unwrapNull = _isUnion && inChain && Symbols.CanBeNull(valueType);
    }

    public static bool IsUnion(ITypeSymbol type) =>
        Symbols.HasAttribute(type, UnionAttribute) || type.AllInterfaces.Any(static i => Symbols.Is(i, UnionInterface));

    public static ImmutableArray<ITypeSymbol> UnionCases(ITypeSymbol union)
    {
        var cases = ImmutableArray.CreateBuilder<ITypeSymbol>();
        if (union is not INamedTypeSymbol named)
        {
            return cases.ToImmutable();
        }

        foreach (IMethodSymbol constructor in named.InstanceConstructors)
        {
            if (constructor.DeclaredAccessibility == Accessibility.Public
                && Symbols.Only(constructor.Parameters) is { } parameter
                && !SymbolEqualityComparer.Default.Equals(parameter.Type, union)
                && !cases.Any(c => SymbolEqualityComparer.Default.Equals(c, parameter.Type)))
            {
                cases.Add(parameter.Type);
            }
        }

        return cases.ToImmutable();
    }

    public void Add(FluentCall call, Scope scope)
    {
        _first ??= call;
        ITypeSymbol? caseType = CaseType(call, out bool reportedByCompiler);
        if (caseType is null)
        {
            if (!reportedByCompiler)
            {
                _context.Report(DiagnosticDescriptors.NotARuleSetCall, call.Invocation, DiagnosticFactory.Shorten(call.Invocation), scope.ParameterName);
            }

            return;
        }

        SyntaxNode typeLocation = Symbols.Only(call.TypeArguments) ?? (SyntaxNode)call.NameSyntax;
        bool valid = CheckCaseType(caseType, typeLocation);
        if (valid)
        {
            _seen.Add(caseType);
        }

        if (Symbols.Only(call.Arguments) is not { NameColon: null } argument)
        {
            _context.Report(DiagnosticDescriptors.RuleBlockMustBeLambda, call.Invocation.ArgumentList, call.Name);
            return;
        }

        ParserContext caseContext = _context.ForCase(caseType, _inChain);
        ImmutableArray<RuleNodeModel>? nodes = BodyParser.Block(caseContext, call, argument.Expression, scope);
        if (!valid || nodes is null)
        {
            return;
        }

        _cases.Add(new CaseModel(caseType.ToDisplayString(Symbols.FullyQualified), Dispatch(caseType), new EquatableArray<RuleNodeModel>(nodes.Value)));
    }

    public CaseSwitchModel? Build()
    {
        if (_isUnion && _first is not null)
        {
            ITypeSymbol[] missing = [.. _unionCases.Where(c => !_seen.Any(s => SymbolEqualityComparer.Default.Equals(s, c)))];
            if (missing.Length != 0)
            {
                _context.Report(
                    DiagnosticDescriptors.MissingUnionCases,
                    _first.NameSyntax,
                    _target.ToDisplayString(),
                    string.Join(", ", missing.Select(static m => "'" + m.ToDisplayString() + "'")));
            }
        }

        return _cases.Count == 0 ? null : new CaseSwitchModel(_unwrapNull, new EquatableArray<CaseModel>(_cases.ToImmutable()));
    }

    private ITypeSymbol? CaseType(FluentCall call, out bool reportedByCompiler)
    {
        reportedByCompiler = false;
        TypeSyntax? syntax = Symbols.Only(call.TypeArguments) ?? LambdaCaseType(call);
        if (syntax is not null)
        {
            ITypeSymbol? type = _context.SemanticModel.GetTypeInfo(syntax, _context.CancellationToken).Type;
            reportedByCompiler = type is null or { TypeKind: TypeKind.Error };
            return reportedByCompiler ? null : type;
        }

        return _context.SemanticModel.GetSymbolInfo(call.Invocation, _context.CancellationToken).Symbol is IMethodSymbol { TypeArguments.Length: 1 } method
            ? method.TypeArguments[0]
            : null;
    }

    private static TypeSyntax? LambdaCaseType(FluentCall call) =>
        Symbols.Only(call.Arguments) is { Expression: ParenthesizedLambdaExpressionSyntax lambda }
        && Symbols.Only(lambda.ParameterList.Parameters) is { Type: GenericNameSyntax { Identifier.ValueText: "RuleSet" } ruleSet }
        && Symbols.Only(ruleSet.TypeArgumentList.Arguments) is { } caseType
            ? caseType
            : null;

    private bool CheckCaseType(ITypeSymbol caseType, SyntaxNode location)
    {
        string caseName = caseType.ToDisplayString();
        if (_isUnion)
        {
            if (!_unionCases.Any(c => SymbolEqualityComparer.Default.Equals(c, caseType)))
            {
                _context.Report(
                    DiagnosticDescriptors.CaseNotAUnionCase,
                    location,
                    caseName,
                    _target.ToDisplayString(),
                    string.Join(", ", _unionCases.Select(static c => "'" + c.ToDisplayString() + "'")));
                return false;
            }
        }
        else if (!Derives(caseType, _target))
        {
            _context.Report(DiagnosticDescriptors.CaseNotDerived, location, caseName, _target.ToDisplayString());
            return false;
        }

        if (_seen.Any(s => SymbolEqualityComparer.Default.Equals(s, caseType)))
        {
            _context.Report(DiagnosticDescriptors.DuplicateCase, location, caseName);
            return false;
        }

        if (Dispatch(caseType) != CaseDispatch.UnionTryGetValue && _seen.FirstOrDefault(s => Derives(caseType, s)) is { } earlier)
        {
            _context.Report(DiagnosticDescriptors.UnreachableCase, location, caseName, earlier.ToDisplayString());
            return false;
        }

        return true;
    }

    private bool Derives(ITypeSymbol derived, ITypeSymbol baseType)
    {
        Conversion conversion = ((CSharpCompilation)_context.Compilation).ClassifyConversion(derived, baseType);
        return !conversion.IsIdentity && conversion.IsImplicit && (conversion.IsReference || conversion.IsBoxing);
    }

    private CaseDispatch Dispatch(ITypeSymbol caseType)
    {
        if (!_isUnion)
        {
            return CaseDispatch.TypeTest;
        }

        bool tryGetValue = _target.GetMembers("TryGetValue").OfType<IMethodSymbol>().Any(m =>
            !m.IsStatic
            && m.DeclaredAccessibility == Accessibility.Public
            && m.ReturnType.SpecialType == SpecialType.System_Boolean
            && m.TypeParameters.IsEmpty
            && Symbols.Only(m.Parameters) is { RefKind: RefKind.Out } parameter
            && SymbolEqualityComparer.Default.Equals(parameter.Type, caseType));
        return tryGetValue ? CaseDispatch.UnionTryGetValue : CaseDispatch.UnionValue;
    }
}
