using System.Globalization;
using System.Text;

namespace Iodine.Validation.Benchmarks.Scenarios;

public static class Agreement
{
    public static void RequireErrorCounts(string scenario, int expected, params ReadOnlySpan<(string Implementation, int Count)> counts)
    {
        bool agree = true;
        foreach ((string _, int count) in counts)
        {
            agree &= count == expected;
        }

        if (agree)
        {
            return;
        }

        var message = new StringBuilder()
            .Append(scenario)
            .Append(": implementations disagree on the error count. Expected ")
            .Append(expected.ToString(CultureInfo.InvariantCulture));

        foreach ((string implementation, int count) in counts)
        {
            message.Append(", ").Append(implementation).Append(' ').Append(count.ToString(CultureInfo.InvariantCulture));
        }

        throw new InvalidOperationException(message.Append('.').ToString());
    }

    public static void RequireSameFields(string scenario, IEnumerable<string> iodine, IEnumerable<string> dataAnnotations)
    {
        string[] left = [.. iodine.Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.OrdinalIgnoreCase)];
        string[] right = [.. dataAnnotations.Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.OrdinalIgnoreCase)];
        if (left.SequenceEqual(right, StringComparer.OrdinalIgnoreCase))
        {
            return;
        }

        throw new InvalidOperationException(
            scenario + ": Iodine flagged [" + string.Join(", ", left) + "] but DataAnnotations flagged [" + string.Join(", ", right) + "].");
    }
}
