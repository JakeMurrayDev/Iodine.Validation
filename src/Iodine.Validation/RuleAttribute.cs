using System;

namespace Iodine.Validation;

/// <summary>
/// Indicates that a static method returning <see cref="bool"/> is a rule that validators can use.
/// </summary>
/// <remarks>
/// The first parameter is the value to validate; further parameters are rule arguments that message templates can
/// name, such as <c>{MaxLength}</c>. The source generator emits a builder extension method for each rule.
/// </remarks>
[AttributeUsage(AttributeTargets.Method, Inherited = false, AllowMultiple = false)]
public sealed class RuleAttribute : Attribute
{
    /// <summary>
    /// Gets or sets the error code. The default is the method name.
    /// </summary>
    public string? Code { get; set; }

    /// <summary>
    /// Gets or sets the default message template, such as <c>"{DisplayName} must not be empty."</c>.
    /// </summary>
    public string? Message { get; set; }
}
