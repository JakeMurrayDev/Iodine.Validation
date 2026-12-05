using System;
using System.Text.Json.Serialization;

namespace Iodine.Validation;

/// <summary>
/// Sets assembly-wide defaults for every validator in the assembly. A <see cref="ValidatorAttribute"/> property overrides them.
/// </summary>
[AttributeUsage(AttributeTargets.Assembly, Inherited = false, AllowMultiple = false)]
public sealed class ValidatorDefaultsAttribute : Attribute
{
    /// <summary>
    /// Gets or sets how member names become path segments.
    /// </summary>
    public PathNaming PathNaming { get; set; }

    /// <summary>
    /// Gets or sets the JSON naming policy that <see cref="Validation.PathNaming.Json"/> applies to members without
    /// <c>[JsonPropertyName]</c>. The default is camel case.
    /// </summary>
    public JsonKnownNamingPolicy JsonNamingPolicy { get; set; }

    /// <summary>
    /// Gets or sets a <c>JsonSerializerContext</c> whose <c>[JsonSourceGenerationOptions]</c> supply the JSON naming policy.
    /// </summary>
    public Type? JsonContext { get; set; }
}
