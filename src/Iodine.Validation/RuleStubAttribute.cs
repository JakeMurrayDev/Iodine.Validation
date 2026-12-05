using System;
using System.ComponentModel;

namespace Iodine.Validation;

/// <summary>
/// Links a builder extension method to the <see cref="RuleAttribute"/> method that implements it.
/// </summary>
/// <remarks>
/// The source generator emits these for rules declared in source; the built-in catalog declares them by hand.
/// </remarks>
[EditorBrowsable(EditorBrowsableState.Never)]
[AttributeUsage(AttributeTargets.Method, Inherited = false, AllowMultiple = false)]
public sealed class RuleStubAttribute : Attribute
{
    /// <summary>
    /// Initializes a new instance of the <see cref="RuleStubAttribute"/> class.
    /// </summary>
    /// <param name="rules">The type that declares the rule method.</param>
    /// <param name="method">The name of the rule method.</param>
    public RuleStubAttribute(Type rules, string method)
    {
        Rules = rules;
        Method = method;
    }

    /// <summary>
    /// Gets the type that declares the rule method.
    /// </summary>
    public Type Rules { get; }

    /// <summary>
    /// Gets the name of the rule method.
    /// </summary>
    public string Method { get; }
}
