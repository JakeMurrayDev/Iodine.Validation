using System;
using System.ComponentModel;

namespace Iodine.Validation;

/// <summary>
/// Builds the per-case rules of <see cref="RuleSet{T}.OneOf{TCase}"/> inside a validator's <c>Rules</c> method.
/// </summary>
/// <typeparam name="T">The type of the value being validated.</typeparam>
/// <typeparam name="TCase">The enumeration of the cases.</typeparam>
/// <remarks>
/// The source generator reads calls on this interface at compile time; no implementation exists.
/// </remarks>
[EditorBrowsable(EditorBrowsableState.Never)]
public interface IOneOfBuilder<T, TCase>
    where TCase : struct, Enum
{
    /// <summary>
    /// Declares rules that apply only when the instance holds <paramref name="case"/>.
    /// </summary>
    /// <param name="case">A constant member of <typeparamref name="TCase"/>.</param>
    /// <param name="rules">The rules to apply to that case.</param>
    /// <returns>The same builder.</returns>
    IOneOfBuilder<T, TCase> When(TCase @case, Action<RuleSet<T>> rules);

    /// <summary>
    /// Declares rules that apply when the instance holds a case that no <see cref="When"/> handles.
    /// </summary>
    /// <param name="rules">The rules to apply to the remaining cases.</param>
    void Otherwise(Action<RuleSet<T>> rules);
}
