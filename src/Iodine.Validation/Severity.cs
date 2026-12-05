namespace Iodine.Validation;

/// <summary>
/// Specifies how serious a validation issue is.
/// </summary>
public enum Severity
{
    /// <summary>
    /// The value is invalid.
    /// </summary>
    Error = 0,

    /// <summary>
    /// The value is valid, but the issue is worth reporting.
    /// </summary>
    Warning = 1,

    /// <summary>
    /// The issue is informational.
    /// </summary>
    Info = 2,
}
