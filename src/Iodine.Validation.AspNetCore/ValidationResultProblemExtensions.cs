using System.Globalization;
using Iodine.Validation.AspNetCore;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Iodine.Validation;

/// <summary>
/// Shapes a <see cref="ValidationResult"/> as an RFC 9457 problem for HTTP responses.
/// </summary>
/// <remarks>
/// The <c>errors</c> member holds only <see cref="Severity.Error"/> issues, keyed by path (ADR 0020).
/// Warnings and information are left out unless requested, in which case they go to the <c>warnings</c> and <c>info</c> extensions.
/// </remarks>
public static class ValidationResultProblemExtensions
{
    /// <summary>
    /// Creates a <c>400 Bad Request</c> validation problem from <paramref name="result"/>.
    /// </summary>
    /// <param name="result">The result to shape.</param>
    /// <param name="formatter">The source of message templates, such as localized resources; <see langword="null"/> to use each rule's default template.</param>
    /// <param name="culture">The culture of the messages; <see langword="null"/> for <see cref="CultureInfo.CurrentUICulture"/>.</param>
    /// <param name="includeWarnings"><see langword="true"/> to add warnings and information to the <c>warnings</c> and <c>info</c> extensions.</param>
    /// <returns>A typed result that writes the problem.</returns>
    /// <remarks>
    /// <see cref="ValidationProblem"/> always has status code 400. For another status code, such as 422, pass
    /// <see cref="ToProblemDetails"/> to <see cref="TypedResults.Problem(Microsoft.AspNetCore.Mvc.ProblemDetails)"/>.
    /// </remarks>
    public static ValidationProblem ToProblem(
        this ValidationResult result,
        IValidationMessageFormatter? formatter = null,
        CultureInfo? culture = null,
        bool includeWarnings = false)
    {
        HttpValidationProblemDetails problem = ProblemShaping.ToProblemDetails(result.Errors, StatusCodes.Status400BadRequest, formatter, culture, includeWarnings);
        return TypedResults.ValidationProblem(problem.Errors, extensions: problem.Extensions);
    }

    /// <summary>
    /// Creates the problem details of <paramref name="result"/> with the specified status code.
    /// </summary>
    /// <param name="result">The result to shape.</param>
    /// <param name="statusCode">The status code of the problem, such as 400 or 422.</param>
    /// <param name="formatter">The source of message templates, such as localized resources; <see langword="null"/> to use each rule's default template.</param>
    /// <param name="culture">The culture of the messages; <see langword="null"/> for <see cref="CultureInfo.CurrentUICulture"/>.</param>
    /// <param name="includeWarnings"><see langword="true"/> to add warnings and information to the <c>warnings</c> and <c>info</c> extensions.</param>
    /// <returns>The problem details.</returns>
    public static HttpValidationProblemDetails ToProblemDetails(
        this ValidationResult result,
        int statusCode = StatusCodes.Status400BadRequest,
        IValidationMessageFormatter? formatter = null,
        CultureInfo? culture = null,
        bool includeWarnings = false) =>
        ProblemShaping.ToProblemDetails(result.Errors, statusCode, formatter, culture, includeWarnings);
}
