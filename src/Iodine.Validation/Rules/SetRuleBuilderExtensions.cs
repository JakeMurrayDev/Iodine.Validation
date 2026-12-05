namespace Iodine.Validation;

/// <summary>
/// Provides the builder methods for the rules in <see cref="SetRules"/>.
/// </summary>
public static class SetRuleBuilderExtensions
{
    /// <summary>
    /// Adds a rule that the value must equal one of the allowed values, using the default equality comparer. A <see langword="null"/> value passes.
    /// </summary>
    /// <typeparam name="T">The type of the value being validated.</typeparam>
    /// <typeparam name="TProperty">The type of the value the chain validates.</typeparam>
    /// <param name="builder">The rule chain.</param>
    /// <param name="values">The allowed values.</param>
    /// <returns>The same builder.</returns>
    [RuleStub(typeof(SetRules), nameof(SetRules.In))]
    public static IRuleBuilder<T, TProperty> In<T, TProperty>(this IRuleBuilder<T, TProperty> builder, params TProperty[] values) =>
        throw RuleSpecification.NotRunnable();

    /// <summary>
    /// Adds a rule that the value must not equal any of the disallowed values, using the default equality comparer. A <see langword="null"/> value passes.
    /// </summary>
    /// <typeparam name="T">The type of the value being validated.</typeparam>
    /// <typeparam name="TProperty">The type of the value the chain validates.</typeparam>
    /// <param name="builder">The rule chain.</param>
    /// <param name="values">The disallowed values.</param>
    /// <returns>The same builder.</returns>
    [RuleStub(typeof(SetRules), nameof(SetRules.NotIn))]
    public static IRuleBuilder<T, TProperty> NotIn<T, TProperty>(this IRuleBuilder<T, TProperty> builder, params TProperty[] values) =>
        throw RuleSpecification.NotRunnable();
}
