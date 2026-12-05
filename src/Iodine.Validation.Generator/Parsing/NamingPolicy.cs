using System.Globalization;
using System.Text;

namespace Iodine.Validation.Generator;

internal enum NamingPolicyKind
{
    None = 0,
    CamelCase = 1,
    SnakeCaseLower = 2,
    SnakeCaseUpper = 3,
    KebabCaseLower = 4,
    KebabCaseUpper = 5,
}

internal static class NamingPolicy
{
    public static string Apply(NamingPolicyKind policy, string name) => policy switch
    {
        NamingPolicyKind.CamelCase => CamelCase(name),
        NamingPolicyKind.SnakeCaseLower => Separated(name, '_', lowercase: true),
        NamingPolicyKind.SnakeCaseUpper => Separated(name, '_', lowercase: false),
        NamingPolicyKind.KebabCaseLower => Separated(name, '-', lowercase: true),
        NamingPolicyKind.KebabCaseUpper => Separated(name, '-', lowercase: false),
        _ => name,
    };

    public static string CamelCase(string name)
    {
        if (name.Length == 0 || !char.IsUpper(name[0]))
        {
            return name;
        }

        char[] chars = name.ToCharArray();
        for (int i = 0; i < chars.Length; i++)
        {
            if (i == 1 && !char.IsUpper(chars[i]))
            {
                break;
            }

            bool hasNext = i + 1 < chars.Length;
            if (i > 0 && hasNext && !char.IsUpper(chars[i + 1]))
            {
                if (chars[i + 1] == ' ')
                {
                    chars[i] = char.ToLowerInvariant(chars[i]);
                }

                break;
            }

            chars[i] = char.ToLowerInvariant(chars[i]);
        }

        return new string(chars);
    }

    public static string Separated(string name, char separator, bool lowercase)
    {
        var sb = new StringBuilder(name.Length + (name.Length / 5));
        SeparatorState state = SeparatorState.NotStarted;

        for (int i = 0; i < name.Length; i++)
        {
            char current = name[i];
            UnicodeCategory category = char.GetUnicodeCategory(current);
            switch (category)
            {
                case UnicodeCategory.UppercaseLetter:
                    switch (state)
                    {
                        case SeparatorState.LowercaseLetterOrDigit:
                        case SeparatorState.SpaceSeparator:
                            sb.Append(separator);
                            break;
                        case SeparatorState.UppercaseLetter when i + 1 < name.Length && char.IsLower(name[i + 1]):
                            sb.Append(separator);
                            break;
                    }

                    sb.Append(lowercase ? char.ToLowerInvariant(current) : current);
                    state = SeparatorState.UppercaseLetter;
                    break;

                case UnicodeCategory.LowercaseLetter:
                case UnicodeCategory.DecimalDigitNumber:
                    if (state == SeparatorState.SpaceSeparator)
                    {
                        sb.Append(separator);
                    }

                    sb.Append(!lowercase && category == UnicodeCategory.LowercaseLetter ? char.ToUpperInvariant(current) : current);
                    state = SeparatorState.LowercaseLetterOrDigit;
                    break;

                case UnicodeCategory.SpaceSeparator:
                    if (state != SeparatorState.NotStarted)
                    {
                        state = SeparatorState.SpaceSeparator;
                    }

                    break;

                default:
                    sb.Append(current);
                    state = SeparatorState.NotStarted;
                    break;
            }
        }

        return sb.ToString();
    }

    private enum SeparatorState
    {
        NotStarted,
        UppercaseLetter,
        LowercaseLetterOrDigit,
        SpaceSeparator,
    }
}
