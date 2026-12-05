namespace Iodine.Validation;

/// <summary>
/// Specifies the dependency-injection lifetime that <c>AddIodineValidators()</c> registers a validator with.
/// </summary>
public enum ValidatorLifetime
{
    /// <summary>
    /// One instance for the application. This is the default.
    /// </summary>
    Singleton = 0,

    /// <summary>
    /// One instance per scope.
    /// </summary>
    Scoped = 1,

    /// <summary>
    /// A new instance each time one is requested.
    /// </summary>
    Transient = 2,
}
