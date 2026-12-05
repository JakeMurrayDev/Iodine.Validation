namespace Iodine.Validation.Tests.Results;

internal static class TestRules
{
    public static readonly RuleDescriptor NotEmpty = Create("NotEmpty", Severity.Error);

    public static readonly RuleDescriptor Weak = Create("Weak", Severity.Warning);

    public static readonly RuleDescriptor Note = Create("Note", Severity.Info);

    public static RuleDescriptor Create(
        string code,
        Severity severity = Severity.Error,
        string template = "'{DisplayName}' is invalid.",
        RuleArg[]? args = null,
        string[]? keys = null,
        string displayName = "Name",
        string propertyName = "Name",
        string? comparisonName = null) =>
        new(code, displayName, propertyName, template, severity, keys ?? [code + "_Error"], args ?? [], comparisonName);
}
