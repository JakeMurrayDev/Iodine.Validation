using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace Iodine.Validation;

/// <summary>
/// Provides the built-in rules for strings.
/// </summary>
/// <remarks>
/// A <see langword="null"/> string passes every rule in this class; combine them with
/// <see cref="PresenceRules.NotNull{TValue}(TValue)"/> or <see cref="PresenceRules.NotEmpty(string)"/> to require a value.
/// Comparisons are ordinal.
/// </remarks>
public static class StringRules
{
    private static ReadOnlySpan<byte> PhoneAsciiTable =>
    [
        0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 1, 1, 1, 1, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        1, 0, 0, 0, 0, 0, 0, 0, 1, 1, 0, 1, 0, 1, 1, 0,
        2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
    ];

    private static ReadOnlySpan<byte> LuhnTable =>
    [
        0, 1, 2, 3, 4, 5, 6, 7, 8, 9,
        0, 2, 4, 6, 8, 1, 3, 5, 7, 9,
    ];

    /// <summary>
    /// Checks that the length of a string lies between two values, including both bounds.
    /// </summary>
    /// <param name="value">The value to validate.</param>
    /// <param name="min">The minimum number of characters.</param>
    /// <param name="max">The maximum number of characters.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> is <see langword="null"/> or has between <paramref name="min"/> and <paramref name="max"/> characters; otherwise, <see langword="false"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [Rule(Message = "{DisplayName} must be between {Min} and {Max} characters.")]
    public static bool Length(string? value, int min, int max) =>
        value is null || (value.Length >= min && value.Length <= max);

    /// <summary>
    /// Checks that a string has at least a number of characters.
    /// </summary>
    /// <param name="value">The value to validate.</param>
    /// <param name="minLength">The minimum number of characters.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> is <see langword="null"/> or has at least <paramref name="minLength"/> characters; otherwise, <see langword="false"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [Rule(Message = "{DisplayName} must be at least {MinLength} characters.")]
    public static bool MinimumLength(string? value, int minLength) => value is null || value.Length >= minLength;

    /// <summary>
    /// Checks that a string has at most a number of characters.
    /// </summary>
    /// <param name="value">The value to validate.</param>
    /// <param name="maxLength">The maximum number of characters.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> is <see langword="null"/> or has at most <paramref name="maxLength"/> characters; otherwise, <see langword="false"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [Rule(Message = "{DisplayName} must be {MaxLength} characters or fewer.")]
    public static bool MaximumLength(string? value, int maxLength) => value is null || value.Length <= maxLength;

    /// <summary>
    /// Checks that a string matches a regular expression.
    /// </summary>
    /// <param name="value">The value to validate.</param>
    /// <param name="regex">A static regular expression, such as a <see cref="GeneratedRegexAttribute"/> method.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> is <see langword="null"/> or matches <paramref name="regex"/>; otherwise, <see langword="false"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [Rule(Message = "{DisplayName} is not in the correct format.")]
    public static bool Matches(string? value, Regex regex)
    {
        ArgumentNullException.ThrowIfNull(regex);
        return value is null || regex.IsMatch(value.AsSpan());
    }

    /// <summary>
    /// Checks that a string looks like an email address: it contains exactly one <c>@</c>, which is neither its first nor its last character.
    /// </summary>
    /// <param name="value">The value to validate.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> is <see langword="null"/> or looks like an email address; otherwise, <see langword="false"/>.</returns>
    /// <remarks>
    /// This is the same check as FluentValidation's default email validator and ASP.NET Core's <c>EmailAddressAttribute</c>.
    /// Only sending an email to the address proves that it exists.
    /// </remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [Rule(Message = "{DisplayName} is not a valid email address.")]
    public static bool EmailAddress(string? value)
    {
        if (value is null)
        {
            return true;
        }

        ReadOnlySpan<char> span = value.AsSpan();
        int index = span.IndexOf('@');
        return index > 0 && (uint)(index + 1) < (uint)span.Length && span.Slice(index + 1).IndexOf('@') < 0;
    }

    /// <summary>
    /// Checks that a string is an absolute HTTP or HTTPS URL.
    /// </summary>
    /// <param name="value">The value to validate.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> is <see langword="null"/> or an absolute <c>http</c> or <c>https</c> URL; otherwise, <see langword="false"/>.</returns>
    /// <remarks>
    /// The URL is parsed with <see cref="Uri.TryCreate(string, UriKind, out Uri)"/>, which allocates a <see cref="Uri"/>
    /// for a valid URL. This is the only string rule that allocates on valid input.
    /// </remarks>
    [Rule(Message = "{DisplayName} must be an absolute HTTP or HTTPS URL.")]
    public static bool Url(string? value)
    {
        if (value is null)
        {
            return true;
        }

        if (!value.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
            && !value.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return Uri.TryCreate(value, UriKind.Absolute, out Uri? uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
    }

    /// <summary>
    /// Checks that a string starts with a prefix, using an ordinal comparison.
    /// </summary>
    /// <param name="value">The value to validate.</param>
    /// <param name="prefix">The required prefix.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> is <see langword="null"/> or starts with <paramref name="prefix"/>; otherwise, <see langword="false"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [Rule(Message = "{DisplayName} must start with '{Prefix}'.")]
    public static bool StartsWith(string? value, string prefix)
    {
        ArgumentNullException.ThrowIfNull(prefix);
        return value is null || value.StartsWith(prefix, StringComparison.Ordinal);
    }

    /// <summary>
    /// Checks that a string ends with a suffix, using an ordinal comparison.
    /// </summary>
    /// <param name="value">The value to validate.</param>
    /// <param name="suffix">The required suffix.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> is <see langword="null"/> or ends with <paramref name="suffix"/>; otherwise, <see langword="false"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [Rule(Message = "{DisplayName} must end with '{Suffix}'.")]
    public static bool EndsWith(string? value, string suffix)
    {
        ArgumentNullException.ThrowIfNull(suffix);
        return value is null || value.EndsWith(suffix, StringComparison.Ordinal);
    }

    /// <summary>
    /// Checks that a string contains a substring, using an ordinal comparison.
    /// </summary>
    /// <param name="value">The value to validate.</param>
    /// <param name="substring">The required substring.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> is <see langword="null"/> or contains <paramref name="substring"/>; otherwise, <see langword="false"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [Rule(Message = "{DisplayName} must contain '{Substring}'.")]
    public static bool Contains(string? value, string substring)
    {
        ArgumentNullException.ThrowIfNull(substring);
        return value is null || value.Contains(substring, StringComparison.Ordinal);
    }

    /// <summary>
    /// Checks that a string looks like a phone number: it contains a digit, and otherwise only digits, white space,
    /// <c>+</c>, <c>-</c>, <c>.</c>, <c>(</c> and <c>)</c>, optionally followed by an extension such as <c>x123</c> or <c>ext. 123</c>.
    /// </summary>
    /// <param name="value">The value to validate.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> is <see langword="null"/> or looks like a phone number; otherwise, <see langword="false"/>.</returns>
    /// <remarks>
    /// This is the same check as the DataAnnotations <c>PhoneAttribute</c>. It doesn't prove that the number exists.
    /// </remarks>
    [Rule(Message = "{DisplayName} is not a valid phone number.")]
    public static bool Phone(string? value)
    {
        if (value is null)
        {
            return true;
        }

        ReadOnlySpan<char> number = TrimEndFast(value.AsSpan());
        if (number.IsEmpty)
        {
            return false;
        }

        number = WithoutExtension(number);
        ref char head = ref MemoryMarshal.GetReference(number);
        ref byte tableRef = ref MemoryMarshal.GetReference(PhoneAsciiTable);
        int digit = 0;
        for (int i = 0; i < number.Length; i++)
        {
            char c = Unsafe.Add(ref head, i);
            if (c < 128)
            {
                byte kind = Unsafe.Add(ref tableRef, c);
                if (kind == 0)
                {
                    return false;
                }

                digit |= kind >> 1;
            }
            else if (char.IsDigit(c))
            {
                digit = 1;
            }
            else if (!char.IsWhiteSpace(c))
            {
                return false;
            }
        }

        return digit != 0;
    }

    /// <summary>
    /// Checks that a string is a credit card number that passes the Luhn checksum.
    /// </summary>
    /// <param name="value">The value to validate.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> is <see langword="null"/>, or contains only digits, spaces and hyphens and its digits pass the Luhn checksum; otherwise, <see langword="false"/>.</returns>
    /// <remarks>
    /// This is the same check as the DataAnnotations <c>CreditCardAttribute</c>, so an empty string passes; add <c>NotEmpty</c> to require a number.
    /// It doesn't check the length, the issuer or whether the card exists.
    /// </remarks>
    [Rule(Message = "{DisplayName} is not a valid credit card number.")]
    public static bool CreditCard(string? value)
    {
        if (value is null)
        {
            return true;
        }

        ReadOnlySpan<char> span = value.AsSpan();
        ref char head = ref MemoryMarshal.GetReference(span);
        ref byte tableRef = ref MemoryMarshal.GetReference(LuhnTable);
        int checksum = 0;
        int offset = 0;
        for (int i = span.Length - 1; i >= 0; i--)
        {
            char c = Unsafe.Add(ref head, i);
            uint digit = (uint)(c - '0');
            if (digit <= 9u)
            {
                checksum += Unsafe.Add(ref tableRef, offset + (int)digit);
                offset = 10 - offset;
            }
            else if (c is not ('-' or ' '))
            {
                return false;
            }
        }

        return checksum % 10 == 0;
    }

    /// <summary>
    /// Checks that a string is valid Base64 text.
    /// </summary>
    /// <param name="value">The value to validate.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> is <see langword="null"/> or valid Base64 text; otherwise, <see langword="false"/>.</returns>
    /// <remarks>
    /// White space is ignored, as by <see cref="Convert.FromBase64String(string)"/>. This is the same check as the
    /// DataAnnotations <c>Base64StringAttribute</c>.
    /// </remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [Rule(Message = "{DisplayName} is not valid Base64 text.")]
    public static bool Base64String(string? value) => value is null || System.Buffers.Text.Base64.IsValid(value.AsSpan());

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static ReadOnlySpan<char> TrimEndFast(ReadOnlySpan<char> span)
    {
        int end = span.Length;
        while (end > 0)
        {
            char c = span[end - 1];
            if ((uint)(c - '!') <= ('~' - '!'))
            {
                break;
            }

            if (!IsWhiteSpaceFast(c))
            {
                break;
            }

            end--;
        }

        return span.Slice(0, end);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool IsDigitFast(char c) => (uint)(c - '0') <= 9u || (c >= 0x80 && char.IsDigit(c));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool IsWhiteSpaceFast(char c) =>
        c == ' ' || (c < 0x80 ? c is '\t' or '\n' or '\v' or '\f' or '\r' : char.IsWhiteSpace(c));

    private static ReadOnlySpan<char> WithoutExtension(ReadOnlySpan<char> number)
    {
        int end = number.Length;
        if (!IsDigitFast(number[end - 1]))
        {
            return number;
        }

        int pos = end - 1;
        while (pos > 0 && IsDigitFast(number[pos - 1]))
        {
            pos--;
        }

        while (pos > 0 && IsWhiteSpaceFast(number[pos - 1]))
        {
            pos--;
        }

        if (pos >= 4
            && number[pos - 1] == '.'
            && (number[pos - 2] | 0x20) == 't'
            && (number[pos - 3] | 0x20) == 'x'
            && (number[pos - 4] | 0x20) == 'e')
        {
            return number.Slice(0, pos - 4);
        }

        if (pos >= 3
            && (number[pos - 1] | 0x20) == 't'
            && (number[pos - 2] | 0x20) == 'x'
            && (number[pos - 3] | 0x20) == 'e')
        {
            return number.Slice(0, pos - 3);
        }

        if (pos >= 1 && (number[pos - 1] | 0x20) == 'x')
        {
            return number.Slice(0, pos - 1);
        }

        return number;
    }
}
