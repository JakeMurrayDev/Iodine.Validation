using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;

namespace Iodine.Validation.Generator;

internal sealed class ResolvedRule
{
    public ResolvedRule(IMethodSymbol method, Dictionary<ITypeParameterSymbol, ITypeSymbol> typeArguments)
    {
        Method = method;
        TypeArguments = typeArguments;
    }

    public IMethodSymbol Method { get; }

    public Dictionary<ITypeParameterSymbol, ITypeSymbol> TypeArguments { get; }

    public string? Code => Symbols.NamedString(Symbols.Attribute(Method, Symbols.RuleAttribute), "Code");

    public string? Message => Symbols.NamedString(Symbols.Attribute(Method, Symbols.RuleAttribute), "Message");

    public string Target => Method.ContainingType.ToDisplayString(Symbols.FullyQualified) + "." + Method.Name;
}

internal static class RuleResolver
{
    public static ResolvedRule? Resolve(ParserContext context, FluentCall call, ITypeSymbol valueType)
    {
        var candidates = new List<IMethodSymbol>();
        SymbolInfo info = context.SemanticModel.GetSymbolInfo(call.Invocation, context.CancellationToken);
        foreach (IMethodSymbol bound in (info.Symbol is { } symbol ? [symbol] : info.CandidateSymbols).OfType<IMethodSymbol>())
        {
            AddFromStub(bound, candidates);
        }

        if (candidates.Count == 0)
        {
            INamedTypeSymbol? builder = context.Compilation.GetTypeByMetadataName(Symbols.RuleBuilderMetadataName);
            if (builder is not null)
            {
                INamedTypeSymbol receiver = builder.Construct(context.ModelType, valueType);
                foreach (IMethodSymbol stub in context.SemanticModel
                             .LookupSymbols(call.Invocation.SpanStart, receiver, call.Name, includeReducedExtensionMethods: true)
                             .OfType<IMethodSymbol>())
                {
                    AddFromStub(stub, candidates);
                }
            }

            foreach (IMethodSymbol method in context.Compilation
                         .GetSymbolsWithName(call.Name, SymbolFilter.Member, context.CancellationToken)
                         .OfType<IMethodSymbol>())
            {
                if (IsRule(method) && !candidates.Contains(method, SymbolEqualityComparer.Default))
                {
                    candidates.Add(method);
                }
            }
        }

        int argumentCount = call.Arguments.Count;
        ResolvedRule? best = null;
        int bestScore = -1;
        foreach (IMethodSymbol candidate in candidates)
        {
            int arityScore = ArityScore(candidate, argumentCount);
            if (arityScore < 0)
            {
                continue;
            }

            var map = new Dictionary<ITypeParameterSymbol, ITypeSymbol>(SymbolEqualityComparer.Default);
            int valueScore = ValueScore(context.Compilation, candidate.Parameters[0].Type, valueType, map);
            if (valueScore < 0)
            {
                continue;
            }

            int score = (valueScore * 2) + arityScore;
            if (score > bestScore)
            {
                best = new ResolvedRule(candidate, map);
                bestScore = score;
            }
        }

        return best;
    }

    public static bool IsRule(IMethodSymbol method) =>
        method.IsStatic
        && method.Parameters.Length >= (Symbols.IsAsyncCheck(method.ReturnType) ? 2 : 1)
        && (method.ReturnType.SpecialType == SpecialType.System_Boolean || Symbols.IsAsyncRule(method))
        && Symbols.HasAttribute(method, Symbols.RuleAttribute);

    public static int RuleArgumentCount(IMethodSymbol method) =>
        method.Parameters.Length - 1 - (Symbols.IsAsyncRule(method) ? 1 : 0);

    public static ITypeSymbol? Substitute(ITypeSymbol type, Dictionary<ITypeParameterSymbol, ITypeSymbol> map) =>
        type is ITypeParameterSymbol parameter
            ? map.TryGetValue(parameter, out ITypeSymbol? argument) ? argument : null
            : ContainsMethodTypeParameter(type) ? null : type;

    private static void AddFromStub(IMethodSymbol method, List<IMethodSymbol> candidates)
    {
        IMethodSymbol stub = (method.ReducedFrom ?? method).OriginalDefinition;
        AttributeData? attribute = Symbols.Attribute(stub, Symbols.RuleStubAttribute);
        if (attribute is not { ConstructorArguments.Length: 2 }
            || attribute.ConstructorArguments[0].Value is not INamedTypeSymbol rules
            || attribute.ConstructorArguments[1].Value is not string name)
        {
            return;
        }

        foreach (IMethodSymbol rule in rules.GetMembers(name).OfType<IMethodSymbol>())
        {
            if (IsRule(rule) && !candidates.Contains(rule, SymbolEqualityComparer.Default))
            {
                candidates.Add(rule);
            }
        }
    }

    private static int ArityScore(IMethodSymbol method, int argumentCount)
    {
        int ruleArguments = RuleArgumentCount(method);
        if (argumentCount == ruleArguments)
        {
            return 1;
        }

        return ruleArguments >= 1 && method.Parameters[ruleArguments].IsParams && argumentCount >= ruleArguments - 1 ? 0 : -1;
    }

    private static int ValueScore(Compilation compilation, ITypeSymbol parameter, ITypeSymbol value, Dictionary<ITypeParameterSymbol, ITypeSymbol> map)
    {
        if (ContainsMethodTypeParameter(parameter))
        {
            return Unify(parameter, value, map) ? 1 : -1;
        }

        if (SymbolEqualityComparer.Default.Equals(parameter, value))
        {
            return 3;
        }

        return compilation.ClassifyCommonConversion(value, parameter).IsImplicit ? 2 : -1;
    }

    private static bool Unify(ITypeSymbol parameter, ITypeSymbol argument, Dictionary<ITypeParameterSymbol, ITypeSymbol> map)
    {
        if (parameter is ITypeParameterSymbol { TypeParameterKind: TypeParameterKind.Method } typeParameter)
        {
            if (map.TryGetValue(typeParameter, out ITypeSymbol? existing))
            {
                return SymbolEqualityComparer.Default.Equals(existing, argument);
            }

            map[typeParameter] = argument;
            return true;
        }

        if (!ContainsMethodTypeParameter(parameter))
        {
            return SymbolEqualityComparer.Default.Equals(parameter, argument);
        }

        if (parameter is IArrayTypeSymbol parameterArray)
        {
            return argument is IArrayTypeSymbol argumentArray && Unify(parameterArray.ElementType, argumentArray.ElementType, map);
        }

        if (parameter is not INamedTypeSymbol named)
        {
            return false;
        }

        IEnumerable<ITypeSymbol> candidates = Symbols.SelfAndBases(argument).Concat(argument.AllInterfaces);
        foreach (INamedTypeSymbol candidate in candidates.OfType<INamedTypeSymbol>())
        {
            if (!SymbolEqualityComparer.Default.Equals(candidate.OriginalDefinition, named.OriginalDefinition))
            {
                continue;
            }

            var attempt = new Dictionary<ITypeParameterSymbol, ITypeSymbol>(map, SymbolEqualityComparer.Default);
            bool unified = true;
            for (int i = 0; i < named.TypeArguments.Length && unified; i++)
            {
                unified = Unify(named.TypeArguments[i], candidate.TypeArguments[i], attempt);
            }

            if (unified)
            {
                foreach (KeyValuePair<ITypeParameterSymbol, ITypeSymbol> pair in attempt)
                {
                    map[pair.Key] = pair.Value;
                }

                return true;
            }
        }

        return false;
    }

    private static bool ContainsMethodTypeParameter(ITypeSymbol type) => type switch
    {
        ITypeParameterSymbol { TypeParameterKind: TypeParameterKind.Method } => true,
        IArrayTypeSymbol array => ContainsMethodTypeParameter(array.ElementType),
        INamedTypeSymbol named => named.TypeArguments.Any(ContainsMethodTypeParameter),
        _ => false,
    };
}
