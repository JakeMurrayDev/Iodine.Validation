using System.ComponentModel;

namespace Iodine.Validation;

/// <summary>
/// The compile-time rule specification builder passed to a validator's <c>Rules</c> method.
/// It is read by the source generator and is never instantiated or executed (ADR 0001, 0016).
/// </summary>
/// <typeparam name="T">The validated type.</typeparam>
[EditorBrowsable(EditorBrowsableState.Never)]
public sealed class RuleSet<T>
{
    private RuleSet()
    {
    }
}
