using Microsoft.CodeAnalysis;

namespace Iodine.Validation.Generator;

internal static class DiagnosticReporter
{
    public static void Report(SourceProductionContext context, EquatableArray<DiagnosticModel> diagnostics)
    {
        foreach (DiagnosticModel d in diagnostics.AsImmutableArray())
        {
            DiagnosticDescriptor descriptor = DiagnosticDescriptors.Get(d.Id);
            Location location = d.FilePath.Length == 0 ? Location.None : Location.Create(d.FilePath, d.Span, d.LineSpan);
            context.ReportDiagnostic(Diagnostic.Create(descriptor, location, [.. d.MessageArgs.AsImmutableArray()]));
        }
    }
}
