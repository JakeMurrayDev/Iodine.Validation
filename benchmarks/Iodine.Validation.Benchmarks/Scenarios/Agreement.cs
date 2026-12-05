using System.Globalization;

namespace Iodine.Validation.Benchmarks.Scenarios;

public static class Agreement
{
    public static void RequireErrorCounts(string scenario, int expected, int handWritten, int iodine, int fluent)
    {
        if (handWritten != expected || iodine != expected || fluent != expected)
        {
            throw new InvalidOperationException(string.Concat(
                scenario,
                ": implementations disagree on the error count. Expected ",
                expected.ToString(CultureInfo.InvariantCulture),
                ", hand-written ",
                handWritten.ToString(CultureInfo.InvariantCulture),
                ", Iodine ",
                iodine.ToString(CultureInfo.InvariantCulture),
                ", FluentValidation ",
                fluent.ToString(CultureInfo.InvariantCulture),
                "."));
        }
    }
}
