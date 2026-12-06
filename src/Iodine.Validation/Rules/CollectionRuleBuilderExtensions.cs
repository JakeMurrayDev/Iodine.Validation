using System;
using System.Collections.Generic;

namespace Iodine.Validation;

/// <summary>
/// Provides the builder methods for the rules in <see cref="CollectionRules"/>.
/// </summary>
public static class CollectionRuleBuilderExtensions
{
    /// <summary>
    /// Adds a rule that the collection must have at least <paramref name="min"/> elements. A <see langword="null"/> collection passes.
    /// </summary>
    /// <typeparam name="T">The type of the value being validated.</typeparam>
    /// <typeparam name="TElement">The type of the elements.</typeparam>
    /// <param name="builder">The rule chain.</param>
    /// <param name="min">The minimum number of elements.</param>
    /// <returns>The same builder.</returns>
    [RuleStub(typeof(CollectionRules), nameof(CollectionRules.MinCount))]
    public static IRuleBuilder<T, IEnumerable<TElement>?> MinCount<T, TElement>(this IRuleBuilder<T, IEnumerable<TElement>?> builder, int min) =>
        throw RuleSpecification.NotRunnable();

    /// <summary>
    /// Adds a rule that the collection must have at most <paramref name="max"/> elements. A <see langword="null"/> collection passes.
    /// </summary>
    /// <typeparam name="T">The type of the value being validated.</typeparam>
    /// <typeparam name="TElement">The type of the elements.</typeparam>
    /// <param name="builder">The rule chain.</param>
    /// <param name="max">The maximum number of elements.</param>
    /// <returns>The same builder.</returns>
    [RuleStub(typeof(CollectionRules), nameof(CollectionRules.MaxCount))]
    public static IRuleBuilder<T, IEnumerable<TElement>?> MaxCount<T, TElement>(this IRuleBuilder<T, IEnumerable<TElement>?> builder, int max) =>
        throw RuleSpecification.NotRunnable();

    /// <summary>
    /// Adds a rule that the collection must have between <paramref name="min"/> and <paramref name="max"/> elements. A <see langword="null"/> collection passes.
    /// </summary>
    /// <typeparam name="T">The type of the value being validated.</typeparam>
    /// <typeparam name="TElement">The type of the elements.</typeparam>
    /// <param name="builder">The rule chain.</param>
    /// <param name="min">The minimum number of elements.</param>
    /// <param name="max">The maximum number of elements.</param>
    /// <returns>The same builder.</returns>
    [RuleStub(typeof(CollectionRules), nameof(CollectionRules.Count))]
    public static IRuleBuilder<T, IEnumerable<TElement>?> Count<T, TElement>(this IRuleBuilder<T, IEnumerable<TElement>?> builder, int min, int max) =>
        throw RuleSpecification.NotRunnable();

    /// <summary>
    /// Adds a rule that the collection must not contain two equal elements, using the default equality comparer. A <see langword="null"/> collection passes.
    /// </summary>
    /// <typeparam name="T">The type of the value being validated.</typeparam>
    /// <typeparam name="TElement">The type of the elements.</typeparam>
    /// <param name="builder">The rule chain.</param>
    /// <returns>The same builder.</returns>
    [RuleStub(typeof(CollectionRules), nameof(CollectionRules.Unique))]
    public static IRuleBuilder<T, IEnumerable<TElement>?> Unique<T, TElement>(this IRuleBuilder<T, IEnumerable<TElement>?> builder) =>
        throw RuleSpecification.NotRunnable();

    /// <summary>
    /// Adds a rule that no two elements of the collection may have equal keys, using the default equality comparer for the keys. A <see langword="null"/> collection passes.
    /// </summary>
    /// <typeparam name="T">The type of the value being validated.</typeparam>
    /// <typeparam name="TElement">The type of the elements.</typeparam>
    /// <typeparam name="TKey">The type of the keys.</typeparam>
    /// <param name="builder">The rule chain.</param>
    /// <param name="keySelector">A capture-free lambda that returns the key of an element, such as <c>x =&gt; x.Sku</c>.</param>
    /// <returns>The same builder.</returns>
    [RuleStub(typeof(CollectionRules), nameof(CollectionRules.Unique))]
    public static IRuleBuilder<T, IEnumerable<TElement>?> Unique<T, TElement, TKey>(this IRuleBuilder<T, IEnumerable<TElement>?> builder, Func<TElement, TKey> keySelector) =>
        throw RuleSpecification.NotRunnable();
}
