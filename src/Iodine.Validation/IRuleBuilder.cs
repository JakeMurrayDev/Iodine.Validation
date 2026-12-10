using System;
using System.ComponentModel;
using System.Threading;
using System.Threading.Tasks;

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
    /// Adds a custom async check of the value. The validator becomes async.
    /// </summary>
    /// <param name="predicate">
    /// A method group or a capture-free lambda that takes the value and a <see cref="CancellationToken"/> and returns
    /// <see langword="true"/> when the value is valid.
    /// </param>
    /// <returns>The same builder.</returns>
    /// <remarks>
    /// The check is skipped when a rule that isn't async has already produced an error, unless the chain calls <see cref="EvenIfInvalid"/>.
    /// </remarks>
    IRuleBuilder<T, TProperty> MustAsync(Func<TProperty, CancellationToken, ValueTask<bool>> predicate);

    /// <summary>
    /// Adds a custom async check of the value that can also read the instance being validated. The validator becomes async.
    /// </summary>
    /// <param name="predicate">
    /// A method group or a capture-free lambda that takes the instance, the value and a <see cref="CancellationToken"/>
    /// and returns <see langword="true"/> when the value is valid.
    /// </param>
    /// <returns>The same builder.</returns>
    IRuleBuilder<T, TProperty> MustAsync(Func<T, TProperty, CancellationToken, ValueTask<bool>> predicate);

    /// <summary>
    /// Runs the chain's async rules even when other rules have already produced an error.
    /// </summary>
    /// <returns>The same builder.</returns>
    IRuleBuilder<T, TProperty> EvenIfInvalid();

    /// <summary>
    /// Validates the elements of a <c>RuleForEach</c> chain concurrently, with at most <paramref name="maxDegree"/> pending at once.
    /// </summary>
    /// <param name="maxDegree">A positive constant: the most elements pending at once.</param>
    /// <returns>The same builder.</returns>
    /// <remarks>Errors are reported in element order, whatever order the elements complete in.</remarks>
    IRuleBuilder<T, TProperty> InParallel(int maxDegree);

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
    /// Sets the path that the chain's issues report, in place of the path of the selected member.
    /// </summary>
    /// <param name="path">
    /// A constant path, such as <c>"Email"</c> for <c>RuleFor(x =&gt; x.Email.Value)</c>, used verbatim: the validator's
    /// <see cref="PathNaming"/> is not applied to it.
    /// </param>
    /// <returns>The same builder.</returns>
    /// <remarks>
    /// The chain's display name becomes the last segment of <paramref name="path"/>, unless <see cref="WithName"/> or a
    /// <c>[Display(Name = ...)]</c> on the selected member names it. Element indices, dictionary keys and nested validators
    /// extend <paramref name="path"/> as they extend a member path, and the generated <c>Paths</c> class lists it.
    /// </remarks>
    IRuleBuilder<T, TProperty> WithPath(string path);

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
