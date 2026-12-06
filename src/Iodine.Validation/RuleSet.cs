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
    /// Composes the rules of another validator of <typeparamref name="T"/> or of a base type or interface of <typeparamref name="T"/>.
    /// </summary>
    /// <typeparam name="TValidator">The validator whose rules to include.</typeparam>
    public void Include<TValidator>()
        where TValidator : class => throw RuleSpecification.NotRunnable();

    /// <summary>
    /// Lowers the DataAnnotations validation attributes on the members of <typeparamref name="T"/> to rules, at compile time.
    /// </summary>
    /// <remarks>
    /// The rules take the place of this call, one rule chain per annotated member in declaration order, as if they had been
    /// written here. No attribute is instantiated and no reflection runs. Attributes that can't be lowered, such as custom
    /// <c>ValidationAttribute</c> subclasses and <c>IValidatableObject</c>, produce a compiler warning.
    /// </remarks>
    public void IncludeDataAnnotations() => throw RuleSpecification.NotRunnable();

    /// <summary>
    /// Declares rules that apply only when the instance is a <typeparamref name="TCase"/>.
    /// </summary>
    /// <typeparam name="TCase">A case type of the union <typeparamref name="T"/>, or a type derived from <typeparamref name="T"/>.</typeparam>
    /// <param name="rules">The rules for the case. Use <c>_ =&gt; { }</c> for a case that needs no rules.</param>
    /// <remarks>
    /// Consecutive <c>Case</c> calls form one switch: at most one case runs, the first that matches. A case adds no path segment.
    /// On a union, every case type needs a <c>Case</c> block.
    /// </remarks>
    public void Case<TCase>(Action<RuleSet<TCase>> rules) => throw RuleSpecification.NotRunnable();
}
