using System.Collections.Generic;

namespace Iodine.Validation;

/// <summary>
/// Provides the builder methods for the rules in <see cref="PresenceRules"/>.
/// </summary>
public static class PresenceRuleBuilderExtensions
{
    /// <summary>
    /// Adds a rule that the value must not be <see langword="null"/>.
    /// </summary>
    /// <typeparam name="T">The type of the value being validated.</typeparam>
    /// <typeparam name="TProperty">The type of the value the chain validates.</typeparam>
    /// <param name="builder">The rule chain.</param>
    /// <returns>The same builder.</returns>
    [RuleStub(typeof(PresenceRules), nameof(PresenceRules.NotNull))]
    public static IRuleBuilder<T, TProperty> NotNull<T, TProperty>(this IRuleBuilder<T, TProperty> builder) =>
        throw RuleSpecification.NotRunnable();

    /// <summary>
    /// Adds a rule that the value must be <see langword="null"/>.
    /// </summary>
    /// <typeparam name="T">The type of the value being validated.</typeparam>
    /// <typeparam name="TProperty">The type of the value the chain validates.</typeparam>
    /// <param name="builder">The rule chain.</param>
    /// <returns>The same builder.</returns>
    [RuleStub(typeof(PresenceRules), nameof(PresenceRules.Null))]
    public static IRuleBuilder<T, TProperty> Null<T, TProperty>(this IRuleBuilder<T, TProperty> builder) =>
        throw RuleSpecification.NotRunnable();

    /// <summary>
    /// Adds a rule that the string must not be <see langword="null"/>, empty, or white space.
    /// </summary>
    /// <typeparam name="T">The type of the value being validated.</typeparam>
    /// <param name="builder">The rule chain.</param>
    /// <returns>The same builder.</returns>
    [RuleStub(typeof(PresenceRules), nameof(PresenceRules.NotEmpty))]
    public static IRuleBuilder<T, string?> NotEmpty<T>(this IRuleBuilder<T, string?> builder) =>
        throw RuleSpecification.NotRunnable();

    /// <summary>
    /// Adds a rule that the collection must not be <see langword="null"/> or empty.
    /// </summary>
    /// <typeparam name="T">The type of the value being validated.</typeparam>
    /// <typeparam name="TElement">The type of the elements.</typeparam>
    /// <param name="builder">The rule chain.</param>
    /// <returns>The same builder.</returns>
    [RuleStub(typeof(PresenceRules), nameof(PresenceRules.NotEmpty))]
    public static IRuleBuilder<T, IEnumerable<TElement>?> NotEmpty<T, TElement>(this IRuleBuilder<T, IEnumerable<TElement>?> builder) =>
        throw RuleSpecification.NotRunnable();

    /// <summary>
    /// Adds a rule that the value must not be the default value of its type.
    /// </summary>
    /// <typeparam name="T">The type of the value being validated.</typeparam>
    /// <typeparam name="TProperty">The type of the value the chain validates.</typeparam>
    /// <param name="builder">The rule chain.</param>
    /// <returns>The same builder.</returns>
    [RuleStub(typeof(PresenceRules), nameof(PresenceRules.NotEmpty))]
    public static IRuleBuilder<T, TProperty> NotEmpty<T, TProperty>(this IRuleBuilder<T, TProperty> builder)
        where TProperty : struct => throw RuleSpecification.NotRunnable();

    /// <summary>
    /// Adds a rule that the nullable value must be neither <see langword="null"/> nor the default value of its underlying type.
    /// </summary>
    /// <typeparam name="T">The type of the value being validated.</typeparam>
    /// <typeparam name="TProperty">The underlying type of the value the chain validates.</typeparam>
    /// <param name="builder">The rule chain.</param>
    /// <returns>The same builder.</returns>
    [RuleStub(typeof(PresenceRules), nameof(PresenceRules.NotEmpty))]
    public static IRuleBuilder<T, TProperty?> NotEmpty<T, TProperty>(this IRuleBuilder<T, TProperty?> builder)
        where TProperty : struct => throw RuleSpecification.NotRunnable();

    /// <summary>
    /// Adds a rule that the string must be <see langword="null"/>, empty, or white space.
    /// </summary>
    /// <typeparam name="T">The type of the value being validated.</typeparam>
    /// <param name="builder">The rule chain.</param>
    /// <returns>The same builder.</returns>
    [RuleStub(typeof(PresenceRules), nameof(PresenceRules.Empty))]
    public static IRuleBuilder<T, string?> Empty<T>(this IRuleBuilder<T, string?> builder) =>
        throw RuleSpecification.NotRunnable();

    /// <summary>
    /// Adds a rule that the collection must be <see langword="null"/> or empty.
    /// </summary>
    /// <typeparam name="T">The type of the value being validated.</typeparam>
    /// <typeparam name="TElement">The type of the elements.</typeparam>
    /// <param name="builder">The rule chain.</param>
    /// <returns>The same builder.</returns>
    [RuleStub(typeof(PresenceRules), nameof(PresenceRules.Empty))]
    public static IRuleBuilder<T, IEnumerable<TElement>?> Empty<T, TElement>(this IRuleBuilder<T, IEnumerable<TElement>?> builder) =>
        throw RuleSpecification.NotRunnable();

    /// <summary>
    /// Adds a rule that the value must be the default value of its type.
    /// </summary>
    /// <typeparam name="T">The type of the value being validated.</typeparam>
    /// <typeparam name="TProperty">The type of the value the chain validates.</typeparam>
    /// <param name="builder">The rule chain.</param>
    /// <returns>The same builder.</returns>
    [RuleStub(typeof(PresenceRules), nameof(PresenceRules.Empty))]
    public static IRuleBuilder<T, TProperty> Empty<T, TProperty>(this IRuleBuilder<T, TProperty> builder)
        where TProperty : struct => throw RuleSpecification.NotRunnable();

    /// <summary>
    /// Adds a rule that the nullable value must be <see langword="null"/> or the default value of its underlying type.
    /// </summary>
    /// <typeparam name="T">The type of the value being validated.</typeparam>
    /// <typeparam name="TProperty">The underlying type of the value the chain validates.</typeparam>
    /// <param name="builder">The rule chain.</param>
    /// <returns>The same builder.</returns>
    [RuleStub(typeof(PresenceRules), nameof(PresenceRules.Empty))]
    public static IRuleBuilder<T, TProperty?> Empty<T, TProperty>(this IRuleBuilder<T, TProperty?> builder)
        where TProperty : struct => throw RuleSpecification.NotRunnable();
}
