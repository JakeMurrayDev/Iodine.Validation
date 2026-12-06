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
}
