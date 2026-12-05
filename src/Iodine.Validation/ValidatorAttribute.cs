using System;

namespace Iodine.Validation;

/// <summary>
/// Marks a <c>sealed partial</c> class deriving from <see cref="Validator{T}"/> for source generation.
/// </summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false, AllowMultiple = false)]
public sealed class ValidatorAttribute : Attribute
{
}
