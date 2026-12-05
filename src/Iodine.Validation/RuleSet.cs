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
}
