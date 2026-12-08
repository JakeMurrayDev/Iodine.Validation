using System;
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
    /// <summary>
    /// Checks that the length of a string lies between two values, including both bounds.
    /// </summary>
    /// <param name="value">The value to validate.</param>
    /// <param name="min">The minimum number of characters.</param>
    /// <param name="max">The maximum number of characters.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> is <see langword="null"/> or has between <paramref name="min"/> and <paramref name="max"/> characters; otherwise, <see langword="false"/>.</returns>
    [Rule(Message = "{DisplayName} must be between {Min} and {Max} characters.")]
    public static bool Length(string? value, int min, int max) =>
        value is null || (value.Length >= min && value.Length <= max);

    /// <summary>
    /// Checks that a string has at least a number of characters.
    /// </summary>
    /// <param name="value">The value to validate.</param>
    /// <param name="minLength">The minimum number of characters.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> is <see langword="null"/> or has at least <paramref name="minLength"/> characters; otherwise, <see langword="false"/>.</returns>
    [Rule(Message = "{DisplayName} must be at least {MinLength} characters.")]
    public static bool MinimumLength(string? value, int minLength) => value is null || value.Length >= minLength;

    /// <summary>
    /// Checks that a string has at most a number of characters.
    /// </summary>
    /// <param name="value">The value to validate.</param>
    /// <param name="maxLength">The maximum number of characters.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> is <see langword="null"/> or has at most <paramref name="maxLength"/> characters; otherwise, <see langword="false"/>.</returns>
    [Rule(Message = "{DisplayName} must be {MaxLength} characters or fewer.")]
    public static bool MaximumLength(string? value, int maxLength) => value is null || value.Length <= maxLength;

    /// <summary>
    /// Checks that a string matches a regular expression.
    /// </summary>
    /// <param name="value">The value to validate.</param>
    /// <param name="regex">A static regular expression, such as a <see cref="GeneratedRegexAttribute"/> method.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> is <see langword="null"/> or matches <paramref name="regex"/>; otherwise, <see langword="false"/>.</returns>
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
    [Rule(Message = "{DisplayName} is not a valid email address.")]
    public static bool EmailAddress(string? value)
    {
        if (value is null)
        {
            return true;
        }

        int index = value.IndexOf('@', StringComparison.Ordinal);
        return index > 0 && index != value.Length - 1 && index == value.LastIndexOf('@');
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

        ReadOnlySpan<char> number = WithoutExtension(value.AsSpan().TrimEnd());
        bool digit = false;
        foreach (char c in number)
        {
            if (char.IsDigit(c))
            {
                digit = true;
            }
            else if (!char.IsWhiteSpace(c) && c is not ('+' or '-' or '.' or '(' or ')'))
            {
                return false;
            }
        }

        return digit;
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

        int checksum = 0;
        bool doubled = false;
        for (int i = value.Length - 1; i >= 0; i--)
        {
            char c = value[i];
            if (c is '-' or ' ')
            {
                continue;
            }

            if (!char.IsAsciiDigit(c))
            {
                return false;
            }

            int digit = (c - '0') * (doubled ? 2 : 1);
            checksum += digit > 9 ? digit - 9 : digit;
            doubled = !doubled;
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
    [Rule(Message = "{DisplayName} is not valid Base64 text.")]
    public static bool Base64String(string? value) => value is null || System.Buffers.Text.Base64.IsValid(value.AsSpan());

    private static ReadOnlySpan<char> WithoutExtension(ReadOnlySpan<char> number)
    {
        foreach (string marker in (ReadOnlySpan<string>)["ext.", "ext", "x"])
        {
            int index = number.LastIndexOf(marker.AsSpan(), StringComparison.OrdinalIgnoreCase);
            if (index >= 0 && IsExtension(number.Slice(index + marker.Length)))
            {
                return number.Slice(0, index);
            }
        }

        return number;
    }

    private static bool IsExtension(ReadOnlySpan<char> extension)
    {
        extension = extension.TrimStart();
        if (extension.IsEmpty)
        {
            return false;
        }

        foreach (char c in extension)
        {
            if (!char.IsDigit(c))
            {
                return false;
            }
        }

        return true;
    }
}
