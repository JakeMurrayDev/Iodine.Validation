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
}
