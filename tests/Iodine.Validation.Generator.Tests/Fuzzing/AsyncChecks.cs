using System.Globalization;

namespace Iodine.Validation.Generator.Tests.Fuzzing;

public static class AsyncChecks
{
    public static bool Passes(object? value, int salt) =>
        ((value is null ? 0 : Convert.ToString(value, CultureInfo.InvariantCulture)!.Length) + salt) % 3 != 0;

    public static ValueTask<bool> Check(object? value, int salt, bool yields, CancellationToken cancellationToken) =>
        yields ? Later(Passes(value, salt), cancellationToken) : new ValueTask<bool>(Passes(value, salt));

    private static async ValueTask<bool> Later(bool result, CancellationToken cancellationToken)
    {
        await Task.Yield();
        cancellationToken.ThrowIfCancellationRequested();
        return result;
    }
}
