using System;
using Microsoft.CodeAnalysis;

namespace Iodine.Validation.Generator;

internal static class DiagnosticDescriptors
{
    public static DiagnosticDescriptor Get(string id) => throw new ArgumentOutOfRangeException(nameof(id), id, "Unknown diagnostic id.");
}
