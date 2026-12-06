using System;

namespace Iodine.Validation;

/// <summary>
/// Represents the outcome of a validation of a value of <typeparamref name="T"/>, with the proof that the value is valid
/// when it is.
/// </summary>
/// <typeparam name="T">The type of the validated value.</typeparam>
/// <remarks>
/// Async methods can't have <see langword="out"/> parameters, so <see cref="IAsyncValidator{T}.TryValidateAsync"/>
/// returns this structure instead.
/// </remarks>
public readonly struct ValidationResult<T>
{
    private readonly T _value;

    internal ValidationResult(T value, ValidationResult result)
    {
        _value = value;
        Result = result;
    }

    /// <summary>
    /// Gets the result of the validation.
    /// </summary>
    public ValidationResult Result { get; }

    /// <summary>
    /// Gets a value indicating whether the validation produced no issue of <see cref="Severity.Error"/>.
    /// </summary>
    public bool IsValid => Result.IsValid;

    /// <summary>
    /// Gets every issue the validation produced, of every severity.
    /// </summary>
    public ReadOnlySpan<ValidationError> Errors => Result.Errors;

    /// <summary>
    /// Gets the proof that the value is valid, if it is.
    /// </summary>
    /// <param name="validated">When this method returns <see langword="true"/>, the proof that the value is valid.</param>
    /// <returns><see langword="true"/> if the value is valid; otherwise, <see langword="false"/>.</returns>
    public bool TryGetValidated(out Validated<T> validated)
    {
        if (Result.IsValid)
        {
            validated = new Validated<T>(_value);
            return true;
        }

        validated = default;
        return false;
    }
}
