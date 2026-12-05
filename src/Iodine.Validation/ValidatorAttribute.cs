using System;

namespace Iodine.Validation;

/// <summary>
/// Indicates that a <see langword="sealed"/> <see langword="partial"/> class deriving from <see cref="Validator{T}"/>
/// is a validator whose implementation is generated from its <c>Rules</c> method.
/// </summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false, AllowMultiple = false)]
public sealed class ValidatorAttribute : Attribute
{
}
