namespace Iodine.Validation;

/// <summary>
/// Specifies how member names become segments of <see cref="ValidationError.Path"/>.
/// </summary>
public enum PathNaming
{
    /// <summary>
    /// The C# member name, such as <c>Address.City</c>. This is the default.
    /// </summary>
    Member = 0,

    /// <summary>
    /// The camel-cased member name, such as <c>address.city</c>.
    /// </summary>
    CamelCase = 1,

    /// <summary>
    /// The JSON property name: <c>[JsonPropertyName]</c> when present; otherwise the configured JSON naming policy.
    /// </summary>
    Json = 2,
}
