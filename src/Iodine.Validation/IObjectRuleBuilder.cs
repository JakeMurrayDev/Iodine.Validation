using System.ComponentModel;

namespace Iodine.Validation;

/// <summary>
/// Builds an object-level rule inside a validator's <c>Rules</c> method.
/// </summary>
/// <typeparam name="T">The type of the value being validated.</typeparam>
/// <remarks>
/// The source generator reads calls on this interface at compile time; no implementation exists.
/// </remarks>
[EditorBrowsable(EditorBrowsableState.Never)]
public interface IObjectRuleBuilder<T>
{
    /// <summary>
    /// Replaces the message template of the rule.
    /// </summary>
    /// <param name="message">A constant message template.</param>
    /// <returns>The same builder.</returns>
    IObjectRuleBuilder<T> WithMessage(string message);

    /// <summary>
    /// Replaces the error code of the rule.
    /// </summary>
    /// <param name="code">A constant error code.</param>
    /// <returns>The same builder.</returns>
    IObjectRuleBuilder<T> WithCode(string code);

    /// <summary>
    /// Sets the severity of the rule.
    /// </summary>
    /// <param name="severity">A constant severity.</param>
    /// <returns>The same builder.</returns>
    IObjectRuleBuilder<T> WithSeverity(Severity severity);

    /// <summary>
    /// Sets the display name that the rule's message uses.
    /// </summary>
    /// <param name="displayName">A constant display name.</param>
    /// <returns>The same builder.</returns>
    IObjectRuleBuilder<T> WithName(string displayName);

    /// <summary>
    /// Evaluates the rule even when a property rule has already produced an error.
    /// </summary>
    /// <returns>The same builder.</returns>
    IObjectRuleBuilder<T> EvenIfPropertiesInvalid();
}
