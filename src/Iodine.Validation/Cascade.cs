namespace Iodine.Validation;

/// <summary>
/// Specifies whether a rule chain continues after a failing rule.
/// </summary>
public enum Cascade
{
    /// <summary>
    /// The chain stops at its first rule that produces an error. This is the default.
    /// </summary>
    Stop = 0,

    /// <summary>
    /// The chain evaluates every rule.
    /// </summary>
    Continue = 1,
}
