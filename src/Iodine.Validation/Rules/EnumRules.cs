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
}
