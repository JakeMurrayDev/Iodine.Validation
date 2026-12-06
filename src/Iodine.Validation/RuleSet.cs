using System;
using System.Collections.Generic;
using System.ComponentModel;

namespace Iodine.Validation;

/// <summary>
/// Represents the rule specification that a validator's <c>Rules</c> method declares for <typeparamref name="T"/>.
/// </summary>
/// <typeparam name="T">The type of the value to validate.</typeparam>
/// <remarks>
/// The source generator reads calls on this type at compile time. It can't be instantiated, and its members never run.
/// </remarks>
[EditorBrowsable(EditorBrowsableState.Never)]
public sealed class RuleSet<T>
{
    private RuleSet()
    {
    }

    /// <summary>
    /// Starts a rule chain for the member that <paramref name="selector"/> selects.
    /// </summary>
    /// <typeparam name="TProperty">The type of the selected member.</typeparam>
    /// <param name="selector">A member-access chain such as <c>x =&gt; x.Address.City</c>.</param>
    /// <returns>A builder for the rules of the chain.</returns>
    public IRuleBuilder<T, TProperty> RuleFor<TProperty>(Func<T, TProperty> selector) => throw RuleSpecification.NotRunnable();

    /// <summary>
    /// Starts a rule chain that applies to every element of the collection that <paramref name="selector"/> selects.
    /// </summary>
    /// <typeparam name="TElement">The type of the elements.</typeparam>
    /// <param name="selector">A member-access chain that selects a collection.</param>
    /// <returns>A builder for the rules that each element must satisfy.</returns>
    public IRuleBuilder<T, TElement> RuleForEach<TElement>(Func<T, IEnumerable<TElement>> selector) => throw RuleSpecification.NotRunnable();

    /// <summary>
    /// Declares an object-level rule that the whole instance must satisfy.
    /// </summary>
    /// <param name="predicate">A method group or a capture-free lambda that returns <see langword="true"/> when the instance is valid.</param>
    /// <returns>A builder for the options of the rule.</returns>
    /// <remarks>
    /// The rule is skipped when a property rule has already produced an error, unless
    /// <see cref="IObjectRuleBuilder{T}.EvenIfPropertiesInvalid"/> is called.
    /// </remarks>
    public IObjectRuleBuilder<T> Must(Func<T, bool> predicate) => throw RuleSpecification.NotRunnable();

    /// <summary>
    /// Declares rules that apply only when <paramref name="condition"/> is <see langword="true"/>.
    /// </summary>
    /// <param name="condition">A method group or a capture-free lambda evaluated once per validation.</param>
    /// <param name="rules">The rules to apply when the condition holds.</param>
    public void When(Func<T, bool> condition, Action<RuleSet<T>> rules) => throw RuleSpecification.NotRunnable();

    /// <summary>
    /// Declares rules that apply only when <paramref name="condition"/> is <see langword="false"/>.
    /// </summary>
    /// <param name="condition">A method group or a capture-free lambda evaluated once per validation.</param>
    /// <param name="rules">The rules to apply when the condition doesn't hold.</param>
    public void Unless(Func<T, bool> condition, Action<RuleSet<T>> rules) => throw RuleSpecification.NotRunnable();

    /// <summary>
    /// Declares rule chains whose async rules start together and are awaited in declaration order.
    /// </summary>
    /// <param name="rules">The rule chains; only <c>RuleFor</c> and <c>RuleForEach</c> are allowed.</param>
    /// <remarks>
    /// Use it only when the async rules don't share a service that isn't thread-safe, such as a database context.
    /// Errors are reported in declaration order, whatever order the rules complete in.
    /// </remarks>
    public void Parallel(Action<RuleSet<T>> rules) => throw RuleSpecification.NotRunnable();

    /// <summary>
    /// Composes the rules of another validator of <typeparamref name="T"/> or of a base type or interface of <typeparamref name="T"/>.
    /// </summary>
    /// <typeparam name="TValidator">The validator whose rules to include.</typeparam>
    public void Include<TValidator>()
        where TValidator : class => throw RuleSpecification.NotRunnable();
}
