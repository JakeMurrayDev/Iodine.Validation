using System;

namespace Iodine.Validation;

/// <summary>
/// Provides the builder methods for the rules in <see cref="ComparisonRules"/>.
/// </summary>
/// <remarks>
/// Each rule accepts a constant or static value, or a selector of another member of the instance (a cross-property comparison).
/// </remarks>
public static class ComparisonRuleBuilderExtensions
{
    /// <summary>
    /// Adds a rule that the value must be equal to a constant or static value.
    /// </summary>
    /// <typeparam name="T">The type of the value being validated.</typeparam>
    /// <typeparam name="TProperty">The type of the value the chain validates.</typeparam>
    /// <param name="builder">The rule chain.</param>
    /// <param name="comparisonValue">The value to compare with.</param>
    /// <returns>The same builder.</returns>
    [RuleStub(typeof(ComparisonRules), nameof(ComparisonRules.Equal))]
    public static IRuleBuilder<T, TProperty> Equal<T, TProperty>(this IRuleBuilder<T, TProperty> builder, TProperty comparisonValue) =>
        throw RuleSpecification.NotRunnable();

    /// <summary>
    /// Adds a rule that the value must be equal to another member of the instance.
    /// </summary>
    /// <typeparam name="T">The type of the value being validated.</typeparam>
    /// <typeparam name="TProperty">The type of the value the chain validates.</typeparam>
    /// <param name="builder">The rule chain.</param>
    /// <param name="comparison">A selector of the member to compare with, such as <c>x =&gt; x.Password</c>.</param>
    /// <returns>The same builder.</returns>
    [RuleStub(typeof(ComparisonRules), nameof(ComparisonRules.Equal))]
    public static IRuleBuilder<T, TProperty> Equal<T, TProperty>(this IRuleBuilder<T, TProperty> builder, Func<T, TProperty> comparison) =>
        throw RuleSpecification.NotRunnable();

    /// <summary>
    /// Adds a rule that the value must not be equal to a constant or static value.
    /// </summary>
    /// <typeparam name="T">The type of the value being validated.</typeparam>
    /// <typeparam name="TProperty">The type of the value the chain validates.</typeparam>
    /// <param name="builder">The rule chain.</param>
    /// <param name="comparisonValue">The value to compare with.</param>
    /// <returns>The same builder.</returns>
    [RuleStub(typeof(ComparisonRules), nameof(ComparisonRules.NotEqual))]
    public static IRuleBuilder<T, TProperty> NotEqual<T, TProperty>(this IRuleBuilder<T, TProperty> builder, TProperty comparisonValue) =>
        throw RuleSpecification.NotRunnable();

    /// <summary>
    /// Adds a rule that the value must not be equal to another member of the instance.
    /// </summary>
    /// <typeparam name="T">The type of the value being validated.</typeparam>
    /// <typeparam name="TProperty">The type of the value the chain validates.</typeparam>
    /// <param name="builder">The rule chain.</param>
    /// <param name="comparison">A selector of the member to compare with, such as <c>x =&gt; x.Password</c>.</param>
    /// <returns>The same builder.</returns>
    [RuleStub(typeof(ComparisonRules), nameof(ComparisonRules.NotEqual))]
    public static IRuleBuilder<T, TProperty> NotEqual<T, TProperty>(this IRuleBuilder<T, TProperty> builder, Func<T, TProperty> comparison) =>
        throw RuleSpecification.NotRunnable();

    /// <summary>
    /// Adds a rule that the value must be less than a constant or static value.
    /// </summary>
    /// <typeparam name="T">The type of the value being validated.</typeparam>
    /// <typeparam name="TProperty">The type of the value the chain validates.</typeparam>
    /// <param name="builder">The rule chain.</param>
    /// <param name="comparisonValue">The value to compare with.</param>
    /// <returns>The same builder.</returns>
    [RuleStub(typeof(ComparisonRules), nameof(ComparisonRules.LessThan))]
    public static IRuleBuilder<T, TProperty> LessThan<T, TProperty>(this IRuleBuilder<T, TProperty> builder, TProperty comparisonValue)
        where TProperty : IComparable<TProperty>? => throw RuleSpecification.NotRunnable();

    /// <summary>
    /// Adds a rule that the value must be less than another member of the instance.
    /// </summary>
    /// <typeparam name="T">The type of the value being validated.</typeparam>
    /// <typeparam name="TProperty">The type of the value the chain validates.</typeparam>
    /// <param name="builder">The rule chain.</param>
    /// <param name="comparison">A selector of the member to compare with, such as <c>x =&gt; x.Start</c>.</param>
    /// <returns>The same builder.</returns>
    [RuleStub(typeof(ComparisonRules), nameof(ComparisonRules.LessThan))]
    public static IRuleBuilder<T, TProperty> LessThan<T, TProperty>(this IRuleBuilder<T, TProperty> builder, Func<T, TProperty> comparison)
        where TProperty : IComparable<TProperty>? => throw RuleSpecification.NotRunnable();

    /// <summary>
    /// Adds a rule that the nullable value must be less than a constant or static value. A <see langword="null"/> value passes.
    /// </summary>
    /// <typeparam name="T">The type of the value being validated.</typeparam>
    /// <typeparam name="TProperty">The underlying type of the value the chain validates.</typeparam>
    /// <param name="builder">The rule chain.</param>
    /// <param name="comparisonValue">The value to compare with.</param>
    /// <returns>The same builder.</returns>
    [RuleStub(typeof(ComparisonRules), nameof(ComparisonRules.LessThan))]
    public static IRuleBuilder<T, TProperty?> LessThan<T, TProperty>(this IRuleBuilder<T, TProperty?> builder, TProperty comparisonValue)
        where TProperty : struct, IComparable<TProperty> => throw RuleSpecification.NotRunnable();

    /// <summary>
    /// Adds a rule that the nullable value must be less than another member of the instance. A <see langword="null"/> value passes.
    /// </summary>
    /// <typeparam name="T">The type of the value being validated.</typeparam>
    /// <typeparam name="TProperty">The underlying type of the value the chain validates.</typeparam>
    /// <param name="builder">The rule chain.</param>
    /// <param name="comparison">A selector of the member to compare with, such as <c>x =&gt; x.Start</c>.</param>
    /// <returns>The same builder.</returns>
    [RuleStub(typeof(ComparisonRules), nameof(ComparisonRules.LessThan))]
    public static IRuleBuilder<T, TProperty?> LessThan<T, TProperty>(this IRuleBuilder<T, TProperty?> builder, Func<T, TProperty> comparison)
        where TProperty : struct, IComparable<TProperty> => throw RuleSpecification.NotRunnable();

    /// <summary>
    /// Adds a rule that the nullable value must be less than another nullable member of the instance. Passes when either is <see langword="null"/>.
    /// </summary>
    /// <typeparam name="T">The type of the value being validated.</typeparam>
    /// <typeparam name="TProperty">The underlying type of the value the chain validates.</typeparam>
    /// <param name="builder">The rule chain.</param>
    /// <param name="comparison">A selector of the member to compare with, such as <c>x =&gt; x.Start</c>.</param>
    /// <returns>The same builder.</returns>
    [RuleStub(typeof(ComparisonRules), nameof(ComparisonRules.LessThan))]
    public static IRuleBuilder<T, TProperty?> LessThan<T, TProperty>(this IRuleBuilder<T, TProperty?> builder, Func<T, TProperty?> comparison)
        where TProperty : struct, IComparable<TProperty> => throw RuleSpecification.NotRunnable();

    /// <summary>
    /// Adds a rule that the value must be less than or equal to a constant or static value.
    /// </summary>
    /// <typeparam name="T">The type of the value being validated.</typeparam>
    /// <typeparam name="TProperty">The type of the value the chain validates.</typeparam>
    /// <param name="builder">The rule chain.</param>
    /// <param name="comparisonValue">The value to compare with.</param>
    /// <returns>The same builder.</returns>
    [RuleStub(typeof(ComparisonRules), nameof(ComparisonRules.LessThanOrEqual))]
    public static IRuleBuilder<T, TProperty> LessThanOrEqual<T, TProperty>(this IRuleBuilder<T, TProperty> builder, TProperty comparisonValue)
        where TProperty : IComparable<TProperty>? => throw RuleSpecification.NotRunnable();

    /// <summary>
    /// Adds a rule that the value must be less than or equal to another member of the instance.
    /// </summary>
    /// <typeparam name="T">The type of the value being validated.</typeparam>
    /// <typeparam name="TProperty">The type of the value the chain validates.</typeparam>
    /// <param name="builder">The rule chain.</param>
    /// <param name="comparison">A selector of the member to compare with, such as <c>x =&gt; x.Start</c>.</param>
    /// <returns>The same builder.</returns>
    [RuleStub(typeof(ComparisonRules), nameof(ComparisonRules.LessThanOrEqual))]
    public static IRuleBuilder<T, TProperty> LessThanOrEqual<T, TProperty>(this IRuleBuilder<T, TProperty> builder, Func<T, TProperty> comparison)
        where TProperty : IComparable<TProperty>? => throw RuleSpecification.NotRunnable();

    /// <summary>
    /// Adds a rule that the nullable value must be less than or equal to a constant or static value. A <see langword="null"/> value passes.
    /// </summary>
    /// <typeparam name="T">The type of the value being validated.</typeparam>
    /// <typeparam name="TProperty">The underlying type of the value the chain validates.</typeparam>
    /// <param name="builder">The rule chain.</param>
    /// <param name="comparisonValue">The value to compare with.</param>
    /// <returns>The same builder.</returns>
    [RuleStub(typeof(ComparisonRules), nameof(ComparisonRules.LessThanOrEqual))]
    public static IRuleBuilder<T, TProperty?> LessThanOrEqual<T, TProperty>(this IRuleBuilder<T, TProperty?> builder, TProperty comparisonValue)
        where TProperty : struct, IComparable<TProperty> => throw RuleSpecification.NotRunnable();

    /// <summary>
    /// Adds a rule that the nullable value must be less than or equal to another member of the instance. A <see langword="null"/> value passes.
    /// </summary>
    /// <typeparam name="T">The type of the value being validated.</typeparam>
    /// <typeparam name="TProperty">The underlying type of the value the chain validates.</typeparam>
    /// <param name="builder">The rule chain.</param>
    /// <param name="comparison">A selector of the member to compare with, such as <c>x =&gt; x.Start</c>.</param>
    /// <returns>The same builder.</returns>
    [RuleStub(typeof(ComparisonRules), nameof(ComparisonRules.LessThanOrEqual))]
    public static IRuleBuilder<T, TProperty?> LessThanOrEqual<T, TProperty>(this IRuleBuilder<T, TProperty?> builder, Func<T, TProperty> comparison)
        where TProperty : struct, IComparable<TProperty> => throw RuleSpecification.NotRunnable();

    /// <summary>
    /// Adds a rule that the nullable value must be less than or equal to another nullable member of the instance. Passes when either is <see langword="null"/>.
    /// </summary>
    /// <typeparam name="T">The type of the value being validated.</typeparam>
    /// <typeparam name="TProperty">The underlying type of the value the chain validates.</typeparam>
    /// <param name="builder">The rule chain.</param>
    /// <param name="comparison">A selector of the member to compare with, such as <c>x =&gt; x.Start</c>.</param>
    /// <returns>The same builder.</returns>
    [RuleStub(typeof(ComparisonRules), nameof(ComparisonRules.LessThanOrEqual))]
    public static IRuleBuilder<T, TProperty?> LessThanOrEqual<T, TProperty>(this IRuleBuilder<T, TProperty?> builder, Func<T, TProperty?> comparison)
        where TProperty : struct, IComparable<TProperty> => throw RuleSpecification.NotRunnable();

    /// <summary>
    /// Adds a rule that the value must be greater than a constant or static value.
    /// </summary>
    /// <typeparam name="T">The type of the value being validated.</typeparam>
    /// <typeparam name="TProperty">The type of the value the chain validates.</typeparam>
    /// <param name="builder">The rule chain.</param>
    /// <param name="comparisonValue">The value to compare with.</param>
    /// <returns>The same builder.</returns>
    [RuleStub(typeof(ComparisonRules), nameof(ComparisonRules.GreaterThan))]
    public static IRuleBuilder<T, TProperty> GreaterThan<T, TProperty>(this IRuleBuilder<T, TProperty> builder, TProperty comparisonValue)
        where TProperty : IComparable<TProperty>? => throw RuleSpecification.NotRunnable();

    /// <summary>
    /// Adds a rule that the value must be greater than another member of the instance.
    /// </summary>
    /// <typeparam name="T">The type of the value being validated.</typeparam>
    /// <typeparam name="TProperty">The type of the value the chain validates.</typeparam>
    /// <param name="builder">The rule chain.</param>
    /// <param name="comparison">A selector of the member to compare with, such as <c>x =&gt; x.Start</c>.</param>
    /// <returns>The same builder.</returns>
    [RuleStub(typeof(ComparisonRules), nameof(ComparisonRules.GreaterThan))]
    public static IRuleBuilder<T, TProperty> GreaterThan<T, TProperty>(this IRuleBuilder<T, TProperty> builder, Func<T, TProperty> comparison)
        where TProperty : IComparable<TProperty>? => throw RuleSpecification.NotRunnable();

    /// <summary>
    /// Adds a rule that the nullable value must be greater than a constant or static value. A <see langword="null"/> value passes.
    /// </summary>
    /// <typeparam name="T">The type of the value being validated.</typeparam>
    /// <typeparam name="TProperty">The underlying type of the value the chain validates.</typeparam>
    /// <param name="builder">The rule chain.</param>
    /// <param name="comparisonValue">The value to compare with.</param>
    /// <returns>The same builder.</returns>
    [RuleStub(typeof(ComparisonRules), nameof(ComparisonRules.GreaterThan))]
    public static IRuleBuilder<T, TProperty?> GreaterThan<T, TProperty>(this IRuleBuilder<T, TProperty?> builder, TProperty comparisonValue)
        where TProperty : struct, IComparable<TProperty> => throw RuleSpecification.NotRunnable();

    /// <summary>
    /// Adds a rule that the nullable value must be greater than another member of the instance. A <see langword="null"/> value passes.
    /// </summary>
    /// <typeparam name="T">The type of the value being validated.</typeparam>
    /// <typeparam name="TProperty">The underlying type of the value the chain validates.</typeparam>
    /// <param name="builder">The rule chain.</param>
    /// <param name="comparison">A selector of the member to compare with, such as <c>x =&gt; x.Start</c>.</param>
    /// <returns>The same builder.</returns>
    [RuleStub(typeof(ComparisonRules), nameof(ComparisonRules.GreaterThan))]
    public static IRuleBuilder<T, TProperty?> GreaterThan<T, TProperty>(this IRuleBuilder<T, TProperty?> builder, Func<T, TProperty> comparison)
        where TProperty : struct, IComparable<TProperty> => throw RuleSpecification.NotRunnable();

    /// <summary>
    /// Adds a rule that the nullable value must be greater than another nullable member of the instance. Passes when either is <see langword="null"/>.
    /// </summary>
    /// <typeparam name="T">The type of the value being validated.</typeparam>
    /// <typeparam name="TProperty">The underlying type of the value the chain validates.</typeparam>
    /// <param name="builder">The rule chain.</param>
    /// <param name="comparison">A selector of the member to compare with, such as <c>x =&gt; x.Start</c>.</param>
    /// <returns>The same builder.</returns>
    [RuleStub(typeof(ComparisonRules), nameof(ComparisonRules.GreaterThan))]
    public static IRuleBuilder<T, TProperty?> GreaterThan<T, TProperty>(this IRuleBuilder<T, TProperty?> builder, Func<T, TProperty?> comparison)
        where TProperty : struct, IComparable<TProperty> => throw RuleSpecification.NotRunnable();

    /// <summary>
    /// Adds a rule that the value must be greater than or equal to a constant or static value.
    /// </summary>
    /// <typeparam name="T">The type of the value being validated.</typeparam>
    /// <typeparam name="TProperty">The type of the value the chain validates.</typeparam>
    /// <param name="builder">The rule chain.</param>
    /// <param name="comparisonValue">The value to compare with.</param>
    /// <returns>The same builder.</returns>
    [RuleStub(typeof(ComparisonRules), nameof(ComparisonRules.GreaterThanOrEqual))]
    public static IRuleBuilder<T, TProperty> GreaterThanOrEqual<T, TProperty>(this IRuleBuilder<T, TProperty> builder, TProperty comparisonValue)
        where TProperty : IComparable<TProperty>? => throw RuleSpecification.NotRunnable();

    /// <summary>
    /// Adds a rule that the value must be greater than or equal to another member of the instance.
    /// </summary>
    /// <typeparam name="T">The type of the value being validated.</typeparam>
    /// <typeparam name="TProperty">The type of the value the chain validates.</typeparam>
    /// <param name="builder">The rule chain.</param>
    /// <param name="comparison">A selector of the member to compare with, such as <c>x =&gt; x.Start</c>.</param>
    /// <returns>The same builder.</returns>
    [RuleStub(typeof(ComparisonRules), nameof(ComparisonRules.GreaterThanOrEqual))]
    public static IRuleBuilder<T, TProperty> GreaterThanOrEqual<T, TProperty>(this IRuleBuilder<T, TProperty> builder, Func<T, TProperty> comparison)
        where TProperty : IComparable<TProperty>? => throw RuleSpecification.NotRunnable();

    /// <summary>
    /// Adds a rule that the nullable value must be greater than or equal to a constant or static value. A <see langword="null"/> value passes.
    /// </summary>
    /// <typeparam name="T">The type of the value being validated.</typeparam>
    /// <typeparam name="TProperty">The underlying type of the value the chain validates.</typeparam>
    /// <param name="builder">The rule chain.</param>
    /// <param name="comparisonValue">The value to compare with.</param>
    /// <returns>The same builder.</returns>
    [RuleStub(typeof(ComparisonRules), nameof(ComparisonRules.GreaterThanOrEqual))]
    public static IRuleBuilder<T, TProperty?> GreaterThanOrEqual<T, TProperty>(this IRuleBuilder<T, TProperty?> builder, TProperty comparisonValue)
        where TProperty : struct, IComparable<TProperty> => throw RuleSpecification.NotRunnable();

    /// <summary>
    /// Adds a rule that the nullable value must be greater than or equal to another member of the instance. A <see langword="null"/> value passes.
    /// </summary>
    /// <typeparam name="T">The type of the value being validated.</typeparam>
    /// <typeparam name="TProperty">The underlying type of the value the chain validates.</typeparam>
    /// <param name="builder">The rule chain.</param>
    /// <param name="comparison">A selector of the member to compare with, such as <c>x =&gt; x.Start</c>.</param>
    /// <returns>The same builder.</returns>
    [RuleStub(typeof(ComparisonRules), nameof(ComparisonRules.GreaterThanOrEqual))]
    public static IRuleBuilder<T, TProperty?> GreaterThanOrEqual<T, TProperty>(this IRuleBuilder<T, TProperty?> builder, Func<T, TProperty> comparison)
        where TProperty : struct, IComparable<TProperty> => throw RuleSpecification.NotRunnable();

    /// <summary>
    /// Adds a rule that the nullable value must be greater than or equal to another nullable member of the instance. Passes when either is <see langword="null"/>.
    /// </summary>
    /// <typeparam name="T">The type of the value being validated.</typeparam>
    /// <typeparam name="TProperty">The underlying type of the value the chain validates.</typeparam>
    /// <param name="builder">The rule chain.</param>
    /// <param name="comparison">A selector of the member to compare with, such as <c>x =&gt; x.Start</c>.</param>
    /// <returns>The same builder.</returns>
    [RuleStub(typeof(ComparisonRules), nameof(ComparisonRules.GreaterThanOrEqual))]
    public static IRuleBuilder<T, TProperty?> GreaterThanOrEqual<T, TProperty>(this IRuleBuilder<T, TProperty?> builder, Func<T, TProperty?> comparison)
        where TProperty : struct, IComparable<TProperty> => throw RuleSpecification.NotRunnable();

    /// <summary>
    /// Adds a rule that the value must lie between two values, including both bounds.
    /// </summary>
    /// <typeparam name="T">The type of the value being validated.</typeparam>
    /// <typeparam name="TProperty">The type of the value the chain validates.</typeparam>
    /// <param name="builder">The rule chain.</param>
    /// <param name="from">The lowest allowed value.</param>
    /// <param name="to">The highest allowed value.</param>
    /// <returns>The same builder.</returns>
    [RuleStub(typeof(ComparisonRules), nameof(ComparisonRules.InclusiveBetween))]
    public static IRuleBuilder<T, TProperty> InclusiveBetween<T, TProperty>(this IRuleBuilder<T, TProperty> builder, TProperty from, TProperty to)
        where TProperty : IComparable<TProperty>? => throw RuleSpecification.NotRunnable();

    /// <summary>
    /// Adds a rule that the value must lie between two values, including both bounds, read from other members of the instance.
    /// </summary>
    /// <typeparam name="T">The type of the value being validated.</typeparam>
    /// <typeparam name="TProperty">The type of the value the chain validates.</typeparam>
    /// <param name="builder">The rule chain.</param>
    /// <param name="from">A selector of the member that holds the lowest allowed value.</param>
    /// <param name="to">A selector of the member that holds the highest allowed value.</param>
    /// <returns>The same builder.</returns>
    [RuleStub(typeof(ComparisonRules), nameof(ComparisonRules.InclusiveBetween))]
    public static IRuleBuilder<T, TProperty> InclusiveBetween<T, TProperty>(this IRuleBuilder<T, TProperty> builder, Func<T, TProperty> from, Func<T, TProperty> to)
        where TProperty : IComparable<TProperty>? => throw RuleSpecification.NotRunnable();

    /// <summary>
    /// Adds a rule that the nullable value must lie between two values, including both bounds. A <see langword="null"/> value passes.
    /// </summary>
    /// <typeparam name="T">The type of the value being validated.</typeparam>
    /// <typeparam name="TProperty">The underlying type of the value the chain validates.</typeparam>
    /// <param name="builder">The rule chain.</param>
    /// <param name="from">The lowest allowed value.</param>
    /// <param name="to">The highest allowed value.</param>
    /// <returns>The same builder.</returns>
    [RuleStub(typeof(ComparisonRules), nameof(ComparisonRules.InclusiveBetween))]
    public static IRuleBuilder<T, TProperty?> InclusiveBetween<T, TProperty>(this IRuleBuilder<T, TProperty?> builder, TProperty from, TProperty to)
        where TProperty : struct, IComparable<TProperty> => throw RuleSpecification.NotRunnable();

    /// <summary>
    /// Adds a rule that the nullable value must lie between two values, including both bounds, read from other members of the instance. A <see langword="null"/> value passes.
    /// </summary>
    /// <typeparam name="T">The type of the value being validated.</typeparam>
    /// <typeparam name="TProperty">The underlying type of the value the chain validates.</typeparam>
    /// <param name="builder">The rule chain.</param>
    /// <param name="from">A selector of the member that holds the lowest allowed value.</param>
    /// <param name="to">A selector of the member that holds the highest allowed value.</param>
    /// <returns>The same builder.</returns>
    [RuleStub(typeof(ComparisonRules), nameof(ComparisonRules.InclusiveBetween))]
    public static IRuleBuilder<T, TProperty?> InclusiveBetween<T, TProperty>(this IRuleBuilder<T, TProperty?> builder, Func<T, TProperty> from, Func<T, TProperty> to)
        where TProperty : struct, IComparable<TProperty> => throw RuleSpecification.NotRunnable();

    /// <summary>
    /// Adds a rule that the value must lie between two values, excluding both bounds.
    /// </summary>
    /// <typeparam name="T">The type of the value being validated.</typeparam>
    /// <typeparam name="TProperty">The type of the value the chain validates.</typeparam>
    /// <param name="builder">The rule chain.</param>
    /// <param name="from">The value that the value must be greater than.</param>
    /// <param name="to">The value that the value must be less than.</param>
    /// <returns>The same builder.</returns>
    [RuleStub(typeof(ComparisonRules), nameof(ComparisonRules.ExclusiveBetween))]
    public static IRuleBuilder<T, TProperty> ExclusiveBetween<T, TProperty>(this IRuleBuilder<T, TProperty> builder, TProperty from, TProperty to)
        where TProperty : IComparable<TProperty>? => throw RuleSpecification.NotRunnable();

    /// <summary>
    /// Adds a rule that the value must lie between two values, excluding both bounds, read from other members of the instance.
    /// </summary>
    /// <typeparam name="T">The type of the value being validated.</typeparam>
    /// <typeparam name="TProperty">The type of the value the chain validates.</typeparam>
    /// <param name="builder">The rule chain.</param>
    /// <param name="from">A selector of the member that the value must be greater than.</param>
    /// <param name="to">A selector of the member that the value must be less than.</param>
    /// <returns>The same builder.</returns>
    [RuleStub(typeof(ComparisonRules), nameof(ComparisonRules.ExclusiveBetween))]
    public static IRuleBuilder<T, TProperty> ExclusiveBetween<T, TProperty>(this IRuleBuilder<T, TProperty> builder, Func<T, TProperty> from, Func<T, TProperty> to)
        where TProperty : IComparable<TProperty>? => throw RuleSpecification.NotRunnable();

    /// <summary>
    /// Adds a rule that the nullable value must lie between two values, excluding both bounds. A <see langword="null"/> value passes.
    /// </summary>
    /// <typeparam name="T">The type of the value being validated.</typeparam>
    /// <typeparam name="TProperty">The underlying type of the value the chain validates.</typeparam>
    /// <param name="builder">The rule chain.</param>
    /// <param name="from">The value that the value must be greater than.</param>
    /// <param name="to">The value that the value must be less than.</param>
    /// <returns>The same builder.</returns>
    [RuleStub(typeof(ComparisonRules), nameof(ComparisonRules.ExclusiveBetween))]
    public static IRuleBuilder<T, TProperty?> ExclusiveBetween<T, TProperty>(this IRuleBuilder<T, TProperty?> builder, TProperty from, TProperty to)
        where TProperty : struct, IComparable<TProperty> => throw RuleSpecification.NotRunnable();

    /// <summary>
    /// Adds a rule that the nullable value must lie between two values, excluding both bounds, read from other members of the instance. A <see langword="null"/> value passes.
    /// </summary>
    /// <typeparam name="T">The type of the value being validated.</typeparam>
    /// <typeparam name="TProperty">The underlying type of the value the chain validates.</typeparam>
    /// <param name="builder">The rule chain.</param>
    /// <param name="from">A selector of the member that the value must be greater than.</param>
    /// <param name="to">A selector of the member that the value must be less than.</param>
    /// <returns>The same builder.</returns>
    [RuleStub(typeof(ComparisonRules), nameof(ComparisonRules.ExclusiveBetween))]
    public static IRuleBuilder<T, TProperty?> ExclusiveBetween<T, TProperty>(this IRuleBuilder<T, TProperty?> builder, Func<T, TProperty> from, Func<T, TProperty> to)
        where TProperty : struct, IComparable<TProperty> => throw RuleSpecification.NotRunnable();
}
