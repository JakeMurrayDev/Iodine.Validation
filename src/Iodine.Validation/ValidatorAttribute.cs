using System;
using System.Text.Json.Serialization;

namespace Iodine.Validation;

/// <summary>
/// Indicates that a <see langword="sealed"/> <see langword="partial"/> class deriving from <see cref="Validator{T}"/>
/// is a validator whose implementation is generated from its <c>Rules</c> method.
/// </summary>
/// <remarks>
/// Every property is read at compile time, so its value must be a constant.
/// </remarks>
[AttributeUsage(AttributeTargets.Class, Inherited = false, AllowMultiple = false)]
public sealed class ValidatorAttribute : Attribute
{
    /// <summary>
    /// Gets or sets a value indicating whether validation stops after the first rule chain that produces an error.
    /// </summary>
    public bool StopOnFirstFailure { get; set; }

    /// <summary>
    /// Gets or sets how member names become path segments. The default comes from <see cref="ValidatorDefaultsAttribute"/>,
    /// or is <see cref="Validation.PathNaming.Member"/>.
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

    /// <summary>
    /// Gets or sets a value indicating whether every error captures its failing value in <see cref="ValidationError.AttemptedValue"/>.
    /// </summary>
    public bool IncludeValues { get; set; }

    /// <summary>
    /// Gets or sets the lifetime that <c>AddIodineValidators()</c> registers the validator with.
    /// </summary>
    public ValidatorLifetime Lifetime { get; set; }

    /// <summary>
    /// Gets or sets how the validator runs its async rules. The default is <see cref="Validation.AsyncExecution.Sequential"/>.
    /// </summary>
    public AsyncExecution AsyncExecution { get; set; }
}
