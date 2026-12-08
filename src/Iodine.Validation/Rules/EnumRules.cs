using System;

namespace Iodine.Validation;

/// <summary>
/// Provides the built-in rules for enumerations.
/// </summary>
public static class EnumRules
{
    /// <summary>
    /// Checks that a value is a named value of its enumeration type.
    /// </summary>
    /// <typeparam name="TEnum">The enumeration type.</typeparam>
    /// <param name="value">The value to validate.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> equals a named value of <typeparamref name="TEnum"/>; otherwise, <see langword="false"/>.</returns>
    /// <remarks>
    /// A combination of flags passes only if the combination itself is a named value. The source generator replaces
    /// calls to this rule with a check against the enumeration's named values, so it doesn't run in generated validators.
    /// For a <see cref="FlagsAttribute"/> enumeration the generated check differs: it accepts any combination of whole
    /// named values, and zero only when zero is a named value. This method can't detect <see cref="FlagsAttribute"/>
    /// without reflection, so called directly it accepts only the named values themselves.
    /// </remarks>
    [Rule(Message = "{DisplayName} has a value that is not in the enumeration.")]
    public static bool IsInEnum<TEnum>(TEnum value)
        where TEnum : struct, Enum => Enum.IsDefined(value);

    /// <summary>
    /// Checks that a nullable value is a named value of its enumeration type. A <see langword="null"/> value passes.
    /// </summary>
    /// <typeparam name="TEnum">The underlying enumeration type.</typeparam>
    /// <param name="value">The value to validate.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> is <see langword="null"/> or equals a named value of <typeparamref name="TEnum"/>; otherwise, <see langword="false"/>.</returns>
    /// <remarks>
    /// A combination of flags passes only if the combination itself is a named value. The source generator replaces
    /// calls to this rule with a check against the enumeration's named values, so it doesn't run in generated validators.
    /// For a <see cref="FlagsAttribute"/> enumeration the generated check differs: it accepts any combination of whole
    /// named values, and zero only when zero is a named value. This method can't detect <see cref="FlagsAttribute"/>
    /// without reflection, so called directly it accepts only the named values themselves.
    /// </remarks>
    [Rule(Message = "{DisplayName} has a value that is not in the enumeration.")]
    public static bool IsInEnum<TEnum>(TEnum? value)
        where TEnum : struct, Enum => !value.HasValue || Enum.IsDefined(value.GetValueOrDefault());

    /// <summary>
    /// Checks that a string is the name of a value of an enumeration type, compared case-sensitively. A <see langword="null"/> string passes.
    /// </summary>
    /// <param name="value">The value to validate.</param>
    /// <param name="enumType">The enumeration type.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> is <see langword="null"/> or the name of a value of <paramref name="enumType"/>; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="ArgumentException"><paramref name="enumType"/> isn't an enumeration type.</exception>
    /// <remarks>
    /// Numeric text, comma-separated flag combinations and names with surrounding white space don't pass. The source
    /// generator replaces calls to this rule with a call to <see cref="IsEnumName{TEnum}(string?)"/>, which doesn't allocate;
    /// called directly, this overload boxes the parsed value.
    /// </remarks>
    [Rule(Message = "{DisplayName} is not a name in the enumeration.")]
    public static bool IsEnumName(string? value, Type enumType) => IsEnumName(value, enumType, caseSensitive: true);

    /// <summary>
    /// Checks that a string is the name of a value of an enumeration type. A <see langword="null"/> string passes.
    /// </summary>
    /// <param name="value">The value to validate.</param>
    /// <param name="enumType">The enumeration type.</param>
    /// <param name="caseSensitive"><see langword="true"/> to compare names case-sensitively; <see langword="false"/> to ignore case.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> is <see langword="null"/> or the name of a value of <paramref name="enumType"/>; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="enumType"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="enumType"/> isn't an enumeration type.</exception>
    /// <remarks>
    /// Numeric text, comma-separated flag combinations and names with surrounding white space don't pass. The source
    /// generator replaces calls to this rule with a call to <see cref="IsEnumName{TEnum}(string?, bool)"/>, which doesn't
    /// allocate; called directly, this overload boxes the parsed value.
    /// </remarks>
    [Rule(Message = "{DisplayName} is not a name in the enumeration.")]
    public static bool IsEnumName(string? value, Type enumType, bool caseSensitive)
    {
        ArgumentNullException.ThrowIfNull(enumType);
        if (!enumType.IsEnum)
        {
            throw new ArgumentException("The type must be an enumeration type.", nameof(enumType));
        }

        return value is null || (IsNameShaped(value) && Enum.TryParse(enumType, value.AsSpan(), !caseSensitive, out _));
    }

    /// <summary>
    /// Checks that a string is the name of a value of <typeparamref name="TEnum"/>, compared case-sensitively. A <see langword="null"/> string passes.
    /// </summary>
    /// <typeparam name="TEnum">The enumeration type.</typeparam>
    /// <param name="value">The value to validate.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> is <see langword="null"/> or the name of a value of <typeparamref name="TEnum"/>; otherwise, <see langword="false"/>.</returns>
    /// <remarks>Generated validators call this overload for <c>IsEnumName(typeof(TEnum))</c>. It doesn't allocate.</remarks>
    public static bool IsEnumName<TEnum>(string? value)
        where TEnum : struct, Enum => IsEnumName<TEnum>(value, caseSensitive: true);

    /// <summary>
    /// Checks that a string is the name of a value of <typeparamref name="TEnum"/>. A <see langword="null"/> string passes.
    /// </summary>
    /// <typeparam name="TEnum">The enumeration type.</typeparam>
    /// <param name="value">The value to validate.</param>
    /// <param name="caseSensitive"><see langword="true"/> to compare names case-sensitively; <see langword="false"/> to ignore case.</param>
    /// <returns><see langword="true"/> if <paramref name="value"/> is <see langword="null"/> or the name of a value of <typeparamref name="TEnum"/>; otherwise, <see langword="false"/>.</returns>
    /// <remarks>Generated validators call this overload for <c>IsEnumName(typeof(TEnum), caseSensitive)</c>. It doesn't allocate.</remarks>
    public static bool IsEnumName<TEnum>(string? value, bool caseSensitive)
        where TEnum : struct, Enum => value is null || (IsNameShaped(value) && Enum.TryParse<TEnum>(value.AsSpan(), !caseSensitive, out _));

    private static bool IsNameShaped(string value) =>
        value.Length != 0
        && !char.IsWhiteSpace(value[0])
        && !char.IsWhiteSpace(value[^1])
        && !char.IsAsciiDigit(value[0])
        && value[0] is not ('-' or '+')
        && !value.Contains(',', StringComparison.Ordinal);
}
