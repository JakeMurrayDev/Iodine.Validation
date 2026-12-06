using System;
using System.ComponentModel;

namespace Iodine.Validation;

/// <summary>
/// Builds a rule chain for a value of <typeparamref name="TProperty"/> inside a validator's <c>Rules</c> method.
/// </summary>
/// <typeparam name="T">The type of the value being validated.</typeparam>
/// <typeparam name="TProperty">The type of the value the chain validates.</typeparam>
/// <remarks>
/// The source generator reads calls on this interface at compile time; no implementation exists.
/// Rules such as <c>NotEmpty</c> are extension methods marked with <see cref="RuleStubAttribute"/>.
/// </remarks>
[EditorBrowsable(EditorBrowsableState.Never)]
public interface IRuleBuilder<T, out TProperty>
{
    /// <summary>
    /// Applies the chain only when <paramref name="condition"/> is <see langword="true"/>. Must precede the chain's rules.
    /// </summary>
    /// <param name="condition">A method group or a capture-free lambda.</param>
    /// <returns>The same builder.</returns>
    IRuleBuilder<T, TProperty> When(Func<T, bool> condition);

    /// <summary>
    /// Applies the chain only when <paramref name="condition"/> is <see langword="false"/>. Must precede the chain's rules.
    /// </summary>
    /// <param name="condition">A method group or a capture-free lambda.</param>
    /// <returns>The same builder.</returns>
    IRuleBuilder<T, TProperty> Unless(Func<T, bool> condition);

    /// <summary>
    /// Adds a custom check of the value.
    /// </summary>
    /// <param name="predicate">A method group or a capture-free lambda that returns <see langword="true"/> when the value is valid.</param>
    /// <returns>The same builder.</returns>
    IRuleBuilder<T, TProperty> Must(Func<TProperty, bool> predicate);

    /// <summary>
    /// Adds a custom check of the value that can also read the instance being validated.
    /// </summary>
    /// <param name="predicate">A method group or a capture-free lambda that returns <see langword="true"/> when the value is valid.</param>
    /// <returns>The same builder.</returns>
    IRuleBuilder<T, TProperty> Must(Func<T, TProperty, bool> predicate);

    /// <summary>
    /// Validates the value with another validator. A <see langword="null"/> value is skipped.
    /// </summary>
    /// <typeparam name="TValidator">A validator of <typeparamref name="TProperty"/>.</typeparam>
    /// <returns>The same builder.</returns>
    IRuleBuilder<T, TProperty> SetValidator<TValidator>()
        where TValidator : class;

    /// <summary>
    /// Replaces the message template of the preceding rule.
    /// </summary>
    /// <param name="message">A constant message template, such as <c>"{DisplayName} is required."</c>.</param>
    /// <returns>The same builder.</returns>
    IRuleBuilder<T, TProperty> WithMessage(string message);

    /// <summary>
    /// Replaces the error code of the preceding rule.
    /// </summary>
    /// <param name="code">A constant error code.</param>
    /// <returns>The same builder.</returns>
    IRuleBuilder<T, TProperty> WithCode(string code);

    /// <summary>
    /// Sets the severity of the preceding rule.
    /// </summary>
    /// <param name="severity">A constant severity.</param>
    /// <returns>The same builder.</returns>
    IRuleBuilder<T, TProperty> WithSeverity(Severity severity);

    /// <summary>
    /// Sets the display name that the chain's messages use.
    /// </summary>
    /// <param name="displayName">A constant display name.</param>
    /// <returns>The same builder.</returns>
    IRuleBuilder<T, TProperty> WithName(string displayName);

    /// <summary>
    /// Sets whether the chain stops at its first failing rule.
    /// </summary>
    /// <param name="mode">A constant cascade mode.</param>
    /// <returns>The same builder.</returns>
    IRuleBuilder<T, TProperty> Cascade(Cascade mode);

    /// <summary>
    /// Captures the failing value in <see cref="ValidationError.AttemptedValue"/> for the chain's errors.
    /// </summary>
    /// <returns>The same builder.</returns>
    IRuleBuilder<T, TProperty> IncludeValue();

    /// <summary>
    /// Applies rules to the value only when it is a <typeparamref name="TCase"/>. A <see langword="null"/> value is skipped.
    /// </summary>
    /// <typeparam name="TCase">A case type of the union <typeparamref name="TProperty"/>, or a type derived from <typeparamref name="TProperty"/>.</typeparam>
    /// <param name="rules">The rules for the case. Use <c>_ =&gt; { }</c> for a case that needs no rules.</param>
    /// <returns>The same builder.</returns>
    /// <remarks>
    /// Consecutive <c>Case</c> calls form one switch: at most one case runs, the first that matches. A case adds no path segment.
    /// On a union, every case type needs a <c>Case</c> block.
    /// </remarks>
    IRuleBuilder<T, TProperty> Case<TCase>(Action<RuleSet<TCase>> rules);
}
