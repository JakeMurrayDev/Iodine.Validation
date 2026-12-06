using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Iodine.Validation.AspNetCore;

internal sealed class ValidationEndpointFilter<T> : IEndpointFilter
{
    private readonly IodineValidationOptions _options;

    internal ValidationEndpointFilter(IodineValidationOptions options) => _options = options;

    public ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        IList<object?> arguments = context.Arguments;
        IServiceProvider services = context.HttpContext.RequestServices;
        IValidator<T>? validator = null;
        bool matched = false;

        for (int i = 0; i < arguments.Count; i++)
        {
            object? argument = arguments[i];
            if (argument is null)
            {
                matched = true;
                continue;
            }

            if (argument is not T value)
            {
                continue;
            }

            matched = true;
            validator ??= services.GetRequiredService<IValidator<T>>();
            ValidationResult result = validator.Validate(in value);
            if (!result.IsValid)
            {
                return new ValueTask<object?>(Problem(result, services));
            }
        }

        if (!matched)
        {
            throw new InvalidOperationException(
                "Validate<" + typeof(T).FullName + ">() was applied to an endpoint that has no parameter of type " + typeof(T).FullName + ".");
        }

        return next(context);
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
