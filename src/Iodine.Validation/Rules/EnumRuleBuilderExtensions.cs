using System;

namespace Iodine.Validation;

/// <summary>
/// Provides the builder methods for the rules in <see cref="EnumRules"/>.
/// </summary>
public static class EnumRuleBuilderExtensions
{
    /// <summary>
    /// Adds a rule that the value must be a named value of its enumeration type.
    /// </summary>
    /// <typeparam name="T">The type of the value being validated.</typeparam>
    /// <typeparam name="TProperty">The enumeration type.</typeparam>
    /// <param name="builder">The rule chain.</param>
    /// <returns>The same builder.</returns>
    [RuleStub(typeof(EnumRules), nameof(EnumRules.IsInEnum))]
    public static IRuleBuilder<T, TProperty> IsInEnum<T, TProperty>(this IRuleBuilder<T, TProperty> builder)
        where TProperty : struct, Enum => throw RuleSpecification.NotRunnable();

    /// <summary>
    /// Adds a rule that the nullable value must be a named value of its enumeration type. A <see langword="null"/> value passes.
    /// </summary>
    /// <typeparam name="T">The type of the value being validated.</typeparam>
    /// <typeparam name="TProperty">The underlying enumeration type.</typeparam>
    /// <param name="builder">The rule chain.</param>
    /// <returns>The same builder.</returns>
    [RuleStub(typeof(EnumRules), nameof(EnumRules.IsInEnum))]
    public static IRuleBuilder<T, TProperty?> IsInEnum<T, TProperty>(this IRuleBuilder<T, TProperty?> builder)
        where TProperty : struct, Enum => throw RuleSpecification.NotRunnable();

    /// <summary>
    /// Adds a rule that the string must be the name of a value of <paramref name="enumType"/>, compared case-sensitively. A <see langword="null"/> string passes.
    /// </summary>
    /// <typeparam name="T">The type of the value being validated.</typeparam>
    /// <param name="builder">The rule chain.</param>
    /// <param name="enumType">The enumeration type, written as <c>typeof(TEnum)</c>.</param>
    /// <returns>The same builder.</returns>
    [RuleStub(typeof(EnumRules), nameof(EnumRules.IsEnumName))]
    public static IRuleBuilder<T, string?> IsEnumName<T>(this IRuleBuilder<T, string?> builder, Type enumType) =>
        throw RuleSpecification.NotRunnable();

    /// <summary>
    /// Adds a rule that the string must be the name of a value of <paramref name="enumType"/>. A <see langword="null"/> string passes.
    /// </summary>
    /// <typeparam name="T">The type of the value being validated.</typeparam>
    /// <param name="builder">The rule chain.</param>
    /// <param name="enumType">The enumeration type, written as <c>typeof(TEnum)</c>.</param>
    /// <param name="caseSensitive"><see langword="true"/> to compare names case-sensitively; <see langword="false"/> to ignore case.</param>
    /// <returns>The same builder.</returns>
    [RuleStub(typeof(EnumRules), nameof(EnumRules.IsEnumName))]
    public static IRuleBuilder<T, string?> IsEnumName<T>(this IRuleBuilder<T, string?> builder, Type enumType, bool caseSensitive) =>
        throw RuleSpecification.NotRunnable();
}
