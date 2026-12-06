using System.Globalization;

namespace Iodine.Validation.Generator.Tests.Fuzzing;

internal static class Differential
{
    public static void AssertAgrees(ValidatorSpec spec, GeneratedValidator validator, FuzzModel model)
    {
        string[] names = [ReferenceInterpreter.Default, .. spec.SetNames()];
        for (int mask = 1; mask < 1 << names.Length; mask++)
        {
            Compare(spec, validator, model, mask, [.. names.Where((_, i) => (mask & (1 << i)) != 0)]);
        }

        bool expected = ReferenceInterpreter.IsValid(spec, model);
        bool actual = validator.IsValid(model);
        if (expected != actual)
        {
            throw new Xunit.Sdk.XunitException("IsValid disagrees for " + Describe(model) + ": expected " + expected + ", generated " + actual);
        }
    }

    public static string Describe(FuzzModel m) =>
        "new FuzzModel("
        + string.Join(
            ", ",
            Literal(m.Name),
            Literal(m.Alias),
            Literal(m.Count),
            Literal(m.Limit),
            m.Bonus is { } bonus ? Literal(bonus) : "null",
            ValidatorSpec.Literal(m.Price),
            ValidatorSpec.Literal(m.Cost),
            Literal(m.Start),
            Literal(m.End),
            "(FuzzColor)" + Literal((int)m.Color),
            m.Inner is { } inner ? "new FuzzInner(" + Literal(inner.Code) + ", " + Literal(inner.Level) + ")" : "null",
            m.Items is null ? "null!" : "[" + string.Join(", ", m.Items.Select(Item)) + "]",
            m.Tags is null ? "null!" : "[" + string.Join(", ", m.Tags.Select(static t => t is null ? "null!" : Literal(t))) + "]",
            m.Shade is { } shade ? "(FuzzColor)" + Literal((int)shade) : "null",
            m.Discount is { } discount ? ValidatorSpec.Literal(discount) : "null",
            m.Due is { } due ? Literal(due) : "null",
            m.Parts is null ? "null!" : m.Parts.GetType().Name + "[" + string.Join(", ", m.Parts.Select(Item)) + "]",
            m.Labels is null ? "null!" : m.Labels.GetType().Name + "[" + string.Join(", ", m.Labels.Select(Literal)) + "]",
            "(FuzzAccess)" + Literal((int)m.Access))
        + ") with { Pet = " + (m.Pet is null ? "null" : "new " + m.Pet) + ", Choice = " + Union(m.Choice.Value) + ", Slot = " + (m.Slot is { } slot ? Union(slot.Value) : "null") + " }";

    private static string Union(object? value) => value switch
    {
        null => "default",
        FuzzItem item => "new(" + Item(item) + ")",
        FuzzInner inner => "new(new FuzzInner(" + Literal(inner.Code) + ", " + Literal(inner.Level) + "))",
        int number => "new(" + Literal(number) + ")",
        _ => value.ToString()!,
    };

    private static void Compare(ValidatorSpec spec, GeneratedValidator validator, FuzzModel model, int sets, IReadOnlyCollection<string> setNames)
    {
        List<Issue> expected = ReferenceInterpreter.Validate(spec, model, setNames);
        ValidationResult result = validator.Validate(model, sets);
        string[] actual = [.. result.Errors.ToArray().Select(static e => new Issue(e.Path, e.Code, e.Severity, e.AttemptedValue, e.Rule.DefaultTemplate == Issue.CustomTemplate ? e.FormatMessage() : null).ToString())];
        string[] wanted = [.. expected.Select(static i => i.ToString())];
        bool expectedValid = !expected.Exists(static i => i.Severity == Severity.Error);
        if (!wanted.SequenceEqual(actual) || result.IsValid != expectedValid)
        {
            throw new Xunit.Sdk.XunitException(
                "Validate(sets: " + sets + ") disagrees for " + Describe(model)
                + "\nexpected (valid=" + expectedValid + "): [" + string.Join(", ", wanted) + "]"
                + "\ngenerated (valid=" + result.IsValid + "): [" + string.Join(", ", actual) + "]");
        }
    }

    private static string Item(FuzzItem? item) => item is null ? "null!" : "new FuzzItem(" + Literal(item.Name) + ", " + Literal(item.Quantity) + ")";

    private static string Literal(string? text) => text is null ? "null" : "\"" + text + "\"";

    private static string Literal(int value) => value.ToString(CultureInfo.InvariantCulture);

    private static string Literal(DateOnly value) =>
        value == default ? "default" : "new DateOnly(" + value.Year + ", " + value.Month + ", " + value.Day + ")";
}
