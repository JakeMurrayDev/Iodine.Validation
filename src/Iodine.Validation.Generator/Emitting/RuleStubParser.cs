using System.Threading;
using Microsoft.CodeAnalysis;

namespace Iodine.Validation.Generator;

internal static class RuleStubParser
{
    public static RuleStubModel Parse(GeneratorAttributeSyntaxContext context, CancellationToken cancellationToken)
    {
        var method = (IMethodSymbol)context.TargetSymbol;
        return new RuleStubModel(
            Namespace: null,
            ContainingType: method.ContainingType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            ContainingTypeName: method.ContainingType.Name,
            IsPublic: false,
            MethodName: method.Name,
            TypeParameters: default,
            Constraints: default,
            ValueType: "",
            Parameters: default,
            Diagnostics: default);
    }
}
