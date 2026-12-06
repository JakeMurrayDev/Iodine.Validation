#if NET11_0_OR_GREATER
using System;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Validation;

namespace Iodine.Validation.AspNetCore;

internal sealed class IodineValidatableTypeInfo<T> : IodineValidatable, IValidatableTypeInfo, IValidatableParameterInfo
{
    internal override Type ModelType => typeof(T);

    public void Validate(object? value, ValidateContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (value is not T model)
        {
            return;
        }

        IServiceProvider services = Services(context);
        IValidator<T> validator = services.GetService<IValidator<T>>()
            ?? throw new InvalidOperationException(
                "No IValidator<" + typeof(T).FullName + "> is registered. A validator with async rules can't run synchronously; validate with ValidateAsync, or call AddIodineValidators().");

        Report(validator.Validate(in model), model, context, services);
    }

    public Task ValidateAsync(object? value, ValidateContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        cancellationToken.ThrowIfCancellationRequested();

        if (value is not T model)
        {
            return Task.CompletedTask;
        }

        IServiceProvider services = Services(context);
        if (services.GetService<IAsyncValidator<T>>() is not { } validator)
        {
            Validate(value, context);
            return Task.CompletedTask;
        }

        ValueTask<ValidationResult> pending = validator.ValidateAsync(model, cancellationToken);
        if (pending.IsCompletedSuccessfully)
        {
            Report(pending.Result, model, context, services);
            return Task.CompletedTask;
        }

        return Awaited(pending, model, context, services);
    }

    public bool TryFindProperty(string propertyName, ValidationOptions validationOptions, [NotNullWhen(true)] out IValidatablePropertyInfo? validatablePropertyInfo)
    {
        validatablePropertyInfo = null;
        return false;
    }

    private static async Task Awaited(ValueTask<ValidationResult> pending, T model, ValidateContext context, IServiceProvider services) =>
        Report(await pending.ConfigureAwait(false), model, context, services);

    private static IServiceProvider Services(ValidateContext context) =>
        context.ServiceProvider
        ?? throw new InvalidOperationException("The validation context has no service provider, so the validator of " + typeof(T).FullName + " can't be resolved.");

    private static void Report(ValidationResult result, T model, ValidateContext context, IServiceProvider services)
    {
        if (result.IsValid)
        {
            return;
        }

        IValidationMessageFormatter? formatter = services.GetService<IValidationMessageFormatter>();
        CultureInfo culture = services.GetService<IOptions<IodineValidationOptions>>()?.Value.Culture ?? CultureInfo.CurrentUICulture;
        string? prefix = context.CurrentValidationPath;

        foreach (Iodine.Validation.ValidationError issue in result.Errors)
        {
            if (issue.Severity != Severity.Error)
            {
                continue;
            }

            string path = issue.Path ?? string.Empty;
            context.AddValidationError(new Microsoft.Extensions.Validation.ValidationError
            {
                Name = path,
                Path = ProblemShaping.Combine(prefix, path),
                ErrorMessage = issue.FormatMessage(formatter, culture),
                Container = model,
            });
        }
    }
}
#endif
