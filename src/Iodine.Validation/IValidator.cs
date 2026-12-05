namespace Iodine.Validation;

/// <summary>
/// Validates values of <typeparamref name="T"/>. Generated validators implement it for dependency injection.
/// </summary>
/// <typeparam name="T">The type of the value to validate.</typeparam>
public interface IValidator<T>
{
    /// <summary>
    /// Validates <paramref name="value"/> with the default rule set and collects every issue.
    /// </summary>
    /// <param name="value">The value to validate.</param>
    /// <returns>The result of the validation.</returns>
    ValidationResult Validate(in T value);

    /// <summary>
    /// Determines whether <paramref name="value"/> passes the default rule set, stopping at the first error.
    /// </summary>
    /// <param name="value">The value to validate.</param>
    /// <returns><see langword="true"/> if the value is valid; otherwise, <see langword="false"/>.</returns>
    bool IsValid(in T value);

    /// <summary>
    /// Validates <paramref name="value"/> with the default rule set and, when it's valid, creates its proof.
    /// </summary>
    /// <param name="value">The value to validate.</param>
    /// <param name="validated">When this method returns <see langword="true"/>, the proof that <paramref name="value"/> is valid.</param>
    /// <param name="result">The result of the validation.</param>
    /// <returns><see langword="true"/> if the value is valid; otherwise, <see langword="false"/>.</returns>
    bool TryValidate(in T value, out Validated<T> validated, out ValidationResult result);
}
