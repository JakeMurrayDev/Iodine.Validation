namespace Iodine.Validation;

/// <summary>
/// Specifies how a validator runs its async rules.
/// </summary>
public enum AsyncExecution
{
    /// <summary>
    /// Each async rule is awaited before the next one starts. This is the default, and the only safe choice when rules
    /// share a service that isn't thread-safe, such as a database context.
    /// </summary>
    Sequential = 0,

    /// <summary>
    /// Every async rule chain starts before any is awaited. Errors are still reported in declaration order.
    /// </summary>
    Parallel = 1,
}
