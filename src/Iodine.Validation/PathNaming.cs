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

    /// <summary>
    /// The protobuf field name, such as <c>shipping_address.postal_code</c>, for members of protobuf-generated messages;
    /// otherwise the C# member name.
    /// </summary>
    Proto = 3,

    /// <summary>
    /// The protobuf JSON name, such as <c>shippingAddress.postalCode</c>: the field's <c>json_name</c> when it sets one;
    /// otherwise the lower camel case of the field name. Members of other types use the camel-cased member name.
    /// </summary>
    ProtoJson = 4,
}
