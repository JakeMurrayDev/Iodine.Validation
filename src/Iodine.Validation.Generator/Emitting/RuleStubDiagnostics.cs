using System.Collections.Immutable;
using Microsoft.CodeAnalysis;

namespace Iodine.Validation.Generator;

internal static class RuleStubDiagnostics
{
    public static ImmutableArray<DiagnosticDescriptor> All => ImmutableArray<DiagnosticDescriptor>.Empty;
}
