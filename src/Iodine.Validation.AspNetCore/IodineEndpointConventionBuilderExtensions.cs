using System;
using Iodine.Validation;
using Iodine.Validation.AspNetCore;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Microsoft.AspNetCore.Builder;

/// <summary>
/// Adds Iodine.Validation to Minimal API endpoints.
/// </summary>
public static class IodineEndpointConventionBuilderExtensions
{
    private const string ProblemContentType = "application/problem+json";

    /// <summary>
    /// Validates every argument of type <typeparamref name="T"/> with its <see cref="IAsyncValidator{T}"/> before the handler runs.
    /// </summary>
    /// <typeparam name="T">The type of the argument to validate.</typeparam>
    /// <param name="builder">The endpoint builder.</param>
    /// <returns>The same endpoint builder.</returns>
    /// <remarks>
    /// <para>
    /// An invalid argument short-circuits the handler with a validation problem whose status code is
    /// <see cref="IodineValidationOptions.StatusCode"/> (400 by default). Warnings and information never fail a request.
    /// The validator is resolved from the request services, so scoped and transient validators work. Validators with async
    /// rules are awaited, and <see cref="HttpContext.RequestAborted"/> cancels them.
    /// </para>
    /// <para>
    /// A <see langword="null"/> argument isn't validated. An endpoint without a parameter of type <typeparamref name="T"/>
    /// throws <see cref="InvalidOperationException"/> on its first request, and the analyzer reports IODINE0180 when
    /// <typeparamref name="T"/> has no validator.
    /// </para>
    /// <para>
    /// The filter replaces Microsoft.Extensions.Validation for the endpoint, so the configured status code and warnings apply
    /// rather than its fixed 400 response. Data annotations on the endpoint's other parameters aren't validated.
    /// </para>
    /// </remarks>
    public static RouteHandlerBuilder Validate<T>(this RouteHandlerBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.Add(static endpoint =>
        {
            IodineValidationOptions options = Options(endpoint.ApplicationServices);
            endpoint.Metadata.Add(new ProducesResponseTypeMetadata(options.StatusCode, typeof(HttpValidationProblemDetails), [ProblemContentType]));
        });

        builder.AddEndpointFilterFactory(static (context, next) =>
        {
            var filter = new ValidationEndpointFilter<T>(Options(context.ApplicationServices));
            return invocation => filter.InvokeAsync(invocation, next);
        });

        builder.DisableValidation();
        return builder;
    }

    private static IodineValidationOptions Options(IServiceProvider services) =>
        services.GetService<IOptions<IodineValidationOptions>>()?.Value ?? new IodineValidationOptions();
}
