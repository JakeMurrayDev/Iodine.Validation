using System;
using Grpc.AspNetCore.Server;
using Iodine.Validation.Grpc;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Registers the gRPC integration of Iodine.Validation.
/// </summary>
public static class IodineGrpcServerBuilderExtensions
{
    /// <summary>
    /// Adds a server interceptor that validates every request message with its registered <c>IAsyncValidator&lt;T&gt;</c>.
    /// </summary>
    /// <param name="builder">The gRPC server builder returned by <c>AddGrpc()</c>.</param>
    /// <param name="configure">Configures the options; <see langword="null"/> to keep the defaults.</param>
    /// <returns>The same builder.</returns>
    /// <remarks>
    /// Validators come from the request's services, so validators of every lifetime work; register them with the generated
    /// <c>AddIodineValidators()</c>. An invalid unary or server-streaming request fails with <c>InvalidArgument</c> before
    /// the service method runs, with a <c>google.rpc.BadRequest</c> in the rich error details. Each message of a client or
    /// duplex stream is validated as the service reads it, and the first invalid one fails the call the same way. Only
    /// <c>Error</c> issues fail a call. Messages use the <c>IValidationMessageFormatter</c> registered in the services, if any.
    /// Calling this method more than once adds the interceptor once.
    /// </remarks>
    public static IGrpcServerBuilder AddIodineValidation(this IGrpcServerBuilder builder, Action<IodineGrpcValidationOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.Services.AddOptions<IodineGrpcValidationOptions>();
        if (configure is not null)
        {
            builder.Services.Configure(configure);
        }

        builder.Services.Configure<GrpcServiceOptions>(static options =>
        {
            foreach (InterceptorRegistration registration in options.Interceptors)
            {
                if (registration.Type == typeof(ValidationInterceptor))
                {
                    return;
                }
            }

            options.Interceptors.Add<ValidationInterceptor>();
        });

        return builder;
    }
}
