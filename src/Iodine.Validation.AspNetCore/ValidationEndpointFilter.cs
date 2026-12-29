using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.Extensions.DependencyInjection;

namespace Iodine.Validation.AspNetCore;

internal sealed class ValidationEndpointFilter<T> : IEndpointFilter
{
    private readonly IodineValidationOptions _options;

    internal ValidationEndpointFilter(IodineValidationOptions options) => _options = options;

    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        IList<object?> arguments = context.Arguments;
        IServiceProvider services = context.HttpContext.RequestServices;
        IAsyncValidator<T>? asyncValidator = null;
        IValidator<T>? validator = null;
        bool matched = false;

        for (int i = 0; i < arguments.Count; i++)
        {
            object? argument = arguments[i];
            if (argument is not T value)
            {
                continue;
            }

            matched = true;
            if (asyncValidator is null && validator is null)
            {
                asyncValidator = services.GetService<IAsyncValidator<T>>();
                validator = asyncValidator is null ? services.GetService<IValidator<T>>() : null;
                if (asyncValidator is null && validator is null)
                {
                    throw new InvalidOperationException(
                        "No IAsyncValidator<" + typeof(T).FullName + "> or IValidator<" + typeof(T).FullName + "> is registered. Call AddIodineValidators().");
                }
            }

            ValidationResult result = asyncValidator is not null
                ? await asyncValidator.ValidateAsync(value, context.HttpContext.RequestAborted).ConfigureAwait(false)
                : validator!.Validate(in value);
            if (!result.IsValid)
            {
                return Problem(result, services);
            }
        }

        if (!matched && !HasNullParameter(context))
        {
            throw new InvalidOperationException(
                "Validate<" + typeof(T).FullName + ">() was applied to an endpoint that has no parameter of type " + typeof(T).FullName + ".");
        }

        return await next(context).ConfigureAwait(false);
    }

    private static bool HasNullParameter(EndpointFilterInvocationContext context)
    {
        if (context.HttpContext.GetEndpoint() is not { } endpoint)
        {
            return false;
        }

        foreach (IParameterBindingMetadata binding in endpoint.Metadata.GetOrderedMetadata<IParameterBindingMetadata>())
        {
            int index = binding.ParameterInfo.Position;
            Type type = binding.ParameterInfo.ParameterType;
            if ((uint)index < (uint)context.Arguments.Count && context.Arguments[index] is null
                && typeof(T).IsAssignableFrom(Nullable.GetUnderlyingType(type) ?? type))
            {
                return true;
            }
        }

        return false;
    }

    private IResult Problem(ValidationResult result, IServiceProvider services)
    {
        IValidationMessageFormatter? formatter = services.GetService<IValidationMessageFormatter>();
        if (_options.StatusCode == StatusCodes.Status400BadRequest)
        {
            return result.ToProblem(formatter, _options.Culture, _options.IncludeWarnings);
        }

        return TypedResults.Problem(result.ToProblemDetails(_options.StatusCode, formatter, _options.Culture, _options.IncludeWarnings));
    }
}
