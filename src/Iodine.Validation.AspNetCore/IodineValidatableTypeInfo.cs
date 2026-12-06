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

        IServiceProvider services = context.ServiceProvider
            ?? throw new InvalidOperationException("The validation context has no service provider, so the validator of " + typeof(T).FullName + " can't be resolved.");
        IValidator<T> validator = services.GetService<IValidator<T>>()
            ?? throw new InvalidOperationException("No IValidator<" + typeof(T).FullName + "> is registered. Call AddIodineValidators().");

        ValidationResult result = validator.Validate(in model);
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

    public Task ValidateAsync(object? value, ValidateContext context, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Validate(value, context);
        return Task.CompletedTask;
    }

    public bool TryFindProperty(string propertyName, ValidationOptions validationOptions, [NotNullWhen(true)] out IValidatablePropertyInfo? validatablePropertyInfo)
    {
        validatablePropertyInfo = null;
        return false;
    }
}
#endif
