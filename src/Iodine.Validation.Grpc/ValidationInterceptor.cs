using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using Grpc.Core;
using Grpc.Core.Interceptors;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Iodine.Validation.Grpc;

internal sealed class ValidationInterceptor(IOptions<IodineGrpcValidationOptions> options) : Interceptor
{
    private readonly IodineGrpcValidationOptions _options = options.Value;

    public override async Task<TResponse> UnaryServerHandler<TRequest, TResponse>(
        TRequest request,
        ServerCallContext context,
        UnaryServerMethod<TRequest, TResponse> continuation)
    {
        await ValidateAsync(request, context).ConfigureAwait(false);
        return await continuation(request, context).ConfigureAwait(false);
    }

    public override async Task ServerStreamingServerHandler<TRequest, TResponse>(
        TRequest request,
        IServerStreamWriter<TResponse> responseStream,
        ServerCallContext context,
        ServerStreamingServerMethod<TRequest, TResponse> continuation)
    {
        await ValidateAsync(request, context).ConfigureAwait(false);
        await continuation(request, responseStream, context).ConfigureAwait(false);
    }

    public override Task<TResponse> ClientStreamingServerHandler<TRequest, TResponse>(
        IAsyncStreamReader<TRequest> requestStream,
        ServerCallContext context,
        ClientStreamingServerMethod<TRequest, TResponse> continuation) =>
        continuation(Wrap(requestStream, context), context);

    public override Task DuplexStreamingServerHandler<TRequest, TResponse>(
        IAsyncStreamReader<TRequest> requestStream,
        IServerStreamWriter<TResponse> responseStream,
        ServerCallContext context,
        DuplexStreamingServerMethod<TRequest, TResponse> continuation) =>
        continuation(Wrap(requestStream, context), responseStream, context);

    private IAsyncStreamReader<TRequest> Wrap<TRequest>(IAsyncStreamReader<TRequest> requestStream, ServerCallContext context)
        where TRequest : class
    {
        IAsyncValidator<TRequest>? validator = Resolve<TRequest>(context);
        return validator is null ? requestStream : new ValidatingStreamReader<TRequest>(requestStream, validator, this, context);
    }

    private ValueTask ValidateAsync<TRequest>(TRequest request, ServerCallContext context)
        where TRequest : class
    {
        IAsyncValidator<TRequest>? validator = Resolve<TRequest>(context);
        return validator is null ? default : ValidateAsync(validator, request, context);
    }

    private async ValueTask ValidateAsync<TRequest>(IAsyncValidator<TRequest> validator, TRequest request, ServerCallContext context)
    {
        ValidationResult result = await validator.ValidateAsync(request, context.CancellationToken).ConfigureAwait(false);
        if (!result.IsValid)
        {
            IServiceProvider services = context.GetHttpContext().RequestServices;
            throw result.ToRpcException(
                _options.Message,
                services.GetService<IValidationMessageFormatter>(),
                _options.Culture ?? CultureInfo.CurrentUICulture);
        }
    }

    private IAsyncValidator<TRequest>? Resolve<TRequest>(ServerCallContext context)
    {
        IAsyncValidator<TRequest>? validator = context.GetHttpContext().RequestServices.GetService<IAsyncValidator<TRequest>>();
        if (validator is null && _options.RequireValidator)
        {
            throw new RpcException(new Status(
                StatusCode.Internal,
                "No IAsyncValidator<" + typeof(TRequest).FullName + "> is registered. Call AddIodineValidators()."));
        }

        return validator;
    }

    private sealed class ValidatingStreamReader<TRequest>(
        IAsyncStreamReader<TRequest> inner,
        IAsyncValidator<TRequest> validator,
        ValidationInterceptor interceptor,
        ServerCallContext context) : IAsyncStreamReader<TRequest>
    {
        public TRequest Current => inner.Current;

        public async Task<bool> MoveNext(CancellationToken cancellationToken)
        {
            if (!await inner.MoveNext(cancellationToken).ConfigureAwait(false))
            {
                return false;
            }

            await interceptor.ValidateAsync(validator, inner.Current, context).ConfigureAwait(false);
            return true;
        }
    }
}
