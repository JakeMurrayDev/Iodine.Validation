using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
#if NET11_0_OR_GREATER
using Iodine.Headless.Blazor;
using Microsoft.AspNetCore.Components.Forms;
#endif

namespace Iodine.Validation.Blazor;

public sealed partial class Validator<TModel>
{
#if NET11_0_OR_GREATER
    private static bool SupportsHeadlessForm => true;

    [CascadingParameter]
    private IFormValidationHost? FormHost { get; set; }

    private bool TryAttachToForm()
    {
        if (FormHost is null)
        {
            return false;
        }

        _formRegistration ??= FormHost.AddValidator(new FormValidator(this));
        return true;
    }

    private sealed class FormValidator(Validator<TModel> owner) : IFormValidator
    {
        public async ValueTask<FormValidationResult> ValidateAsync(FormValidationRequest request, CancellationToken cancellationToken)
        {
            TModel model = owner.Model ?? throw new InvalidOperationException(
                "Validator<" + s_modelName + "> inside a Form needs the Model parameter.");
            ValidationResult result = await owner.RunAsync(model, cancellationToken);
            var verdict = new FormValidationResult { IsComplete = true };
            foreach (ValidationError error in result.Errors)
            {
                MessageSeverity severity = error.Severity == Severity.Error ? MessageSeverity.Error : MessageSeverity.Warning;
                string message = owner.Format(error);
                if (owner.TryGetField(model, error, out FieldIdentifier field))
                {
                    verdict.Add(field, message, severity);
                }
                else
                {
                    verdict.AddFormMessage(message, severity);
                }
            }

            await owner.NotifyValidatedAsync(result);
            return verdict;
        }
    }
#else
    private static bool SupportsHeadlessForm => false;

    private static bool TryAttachToForm() => false;
#endif
}
