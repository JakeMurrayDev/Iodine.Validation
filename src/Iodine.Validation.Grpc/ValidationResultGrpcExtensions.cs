using System;
using System.Globalization;
using Google.Protobuf.WellKnownTypes;
using Google.Rpc;
using Grpc.Core;

namespace Iodine.Validation;

/// <summary>
/// Shapes a <see cref="ValidationResult"/> as gRPC rich error details (<c>google.rpc.BadRequest</c>).
/// </summary>
/// <remarks>
/// Only <see cref="Severity.Error"/> issues become field violations; warnings and information have no place in a gRPC
/// error. Each violation's <c>field</c> is the issue's path (ADR 0020); validators that use <see cref="PathNaming.Proto"/>
/// produce the proto field paths that AIP-193 expects, such as <c>lines[2].sku</c>.
/// </remarks>
public static class ValidationResultGrpcExtensions
{
    /// <summary>
    /// The status message used when none is specified.
    /// </summary>
    public const string DefaultMessage = "The request is invalid.";

    /// <summary>
    /// Creates a <c>google.rpc.BadRequest</c> that holds a field violation for each error of <paramref name="result"/>.
    /// </summary>
    /// <param name="result">The result to shape.</param>
    /// <param name="formatter">The source of message templates, such as localized resources; <see langword="null"/> to use each rule's default template.</param>
    /// <param name="culture">The culture of the messages; <see langword="null"/> for the invariant culture.</param>
    /// <returns>The bad request details. Each violation's <c>field</c> is the path, <c>description</c> the message and <c>reason</c> the rule's code.</returns>
    public static BadRequest ToBadRequest(this ValidationResult result, IValidationMessageFormatter? formatter = null, CultureInfo? culture = null) =>
        ToBadRequest(result.Errors, formatter, culture);

    /// <summary>
    /// Creates a <c>google.rpc.Status</c> with code <see cref="StatusCode.InvalidArgument"/> whose details hold the
    /// <c>google.rpc.BadRequest</c> of <paramref name="result"/>.
    /// </summary>
    /// <param name="result">The result to shape.</param>
    /// <param name="message">The status message; <see langword="null"/> for <see cref="DefaultMessage"/>.</param>
    /// <param name="formatter">The source of message templates, such as localized resources; <see langword="null"/> to use each rule's default template.</param>
    /// <param name="culture">The culture of the messages; <see langword="null"/> for the invariant culture.</param>
    /// <returns>The status.</returns>
    public static Google.Rpc.Status ToRpcStatus(
        this ValidationResult result,
        string? message = null,
        IValidationMessageFormatter? formatter = null,
        CultureInfo? culture = null) =>
        new()
        {
            Code = (int)Code.InvalidArgument,
            Message = message ?? DefaultMessage,
            Details = { Any.Pack(ToBadRequest(result.Errors, formatter, culture)) },
        };

    /// <summary>
    /// Creates an <see cref="RpcException"/> with status <see cref="StatusCode.InvalidArgument"/> that carries the
    /// <c>google.rpc.BadRequest</c> of <paramref name="result"/> as rich error details.
    /// </summary>
    /// <param name="result">The result to shape.</param>
    /// <param name="message">The status message; <see langword="null"/> for <see cref="DefaultMessage"/>.</param>
    /// <param name="formatter">The source of message templates, such as localized resources; <see langword="null"/> to use each rule's default template.</param>
    /// <param name="culture">The culture of the messages; <see langword="null"/> for the invariant culture.</param>
    /// <returns>The exception. Clients read the details with <c>GetRpcStatus()</c> and <c>GetDetail&lt;BadRequest&gt;()</c>.</returns>
    public static RpcException ToRpcException(
        this ValidationResult result,
        string? message = null,
        IValidationMessageFormatter? formatter = null,
        CultureInfo? culture = null) =>
        result.ToRpcStatus(message, formatter, culture).ToRpcException();

    private static BadRequest ToBadRequest(ReadOnlySpan<ValidationError> issues, IValidationMessageFormatter? formatter, CultureInfo? culture)
    {
        var badRequest = new BadRequest();
        foreach (ValidationError issue in issues)
        {
            if (issue.Severity != Severity.Error)
            {
                continue;
            }

            badRequest.FieldViolations.Add(new BadRequest.Types.FieldViolation
            {
                Field = issue.Path ?? string.Empty,
                Description = issue.FormatMessage(formatter, culture),
                Reason = issue.Code,
            });
        }

        return badRequest;
    }
}
