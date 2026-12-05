using System;
using System.ComponentModel;

namespace Iodine.Validation;

/// <summary>
/// Provides the rule-set members of <see cref="RuleSet{T}"/>.
/// </summary>
/// <remarks>
/// These members are extension methods only because a type can't declare a member with its own name.
/// Like every member of <see cref="RuleSet{T}"/>, they're read by the source generator and never run.
/// </remarks>
[EditorBrowsable(EditorBrowsableState.Never)]
public static class RuleSetExtensions
{
    /// <summary>
    /// Declares rules that apply only when the rule set <paramref name="sets"/> is requested.
    /// </summary>
    /// <typeparam name="T">The type of the value to validate.</typeparam>
    /// <typeparam name="TSets">The validator's generated <c>Sets</c> enumeration.</typeparam>
    /// <param name="ruleSet">The rule specification.</param>
    /// <param name="sets">A member of the validator's generated <c>Sets</c> enumeration, such as <c>Sets.Create</c>.</param>
    /// <param name="rules">The rules that belong to the rule set.</param>
    public static void RuleSet<T, TSets>(this RuleSet<T> ruleSet, TSets sets, Action<RuleSet<T>> rules)
        where TSets : struct, Enum => throw RuleSpecification.NotRunnable();
}
