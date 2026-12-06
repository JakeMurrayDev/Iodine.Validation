namespace Iodine.Validation.Generator.Tests.Fuzzing;

internal static class FlagsReference
{
    public static bool IsInEnum<TEnum>(TEnum value)
        where TEnum : struct, Enum
    {
        ulong bits = Convert.ToUInt64(value, System.Globalization.CultureInfo.InvariantCulture);
        ulong[] named = [.. Enum.GetValues<TEnum>().Select(v => Convert.ToUInt64(v, System.Globalization.CultureInfo.InvariantCulture))];

        if (bits == 0)
        {
            return named.Contains(0UL);
        }

        ulong built = 0;
        foreach (ulong n in named)
        {
            if ((n & ~bits) == 0)
            {
                built |= n;
            }
        }

        return built == bits;
    }
}
