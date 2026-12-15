using System;
using System.Collections.Generic;
using System.Globalization;
#if !NET11_0_OR_GREATER
using System.Linq;
#endif
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.DependencyInjection;

namespace Iodine.Validation.Blazor;

/// <summary>
/// Validates a form's model with its Iodine validator and shows each issue next to the control bound to the member it was
/// reported on.
/// </summary>
/// <typeparam name="TModel">The type of the model.</typeparam>
/// <remarks>
/// <para>
/// Place it inside an <c>EditForm</c>, or, on .NET 11, inside an Iodine.Headless.Blazor <c>Form</c>:
/// </para>
/// <code>
/// &lt;EditForm Model="order"&gt;&lt;Validator Model="order" /&gt;...&lt;/EditForm&gt;
/// &lt;Form&gt;&lt;Validator Model="order" /&gt;...&lt;/Form&gt;
/// </code>
/// <para>
/// The validator is the <see cref="IAsyncValidator{T}"/> registered for <typeparamref name="TModel"/>, which
/// <c>AddIodineValidators()</c> registers, unless <see cref="Validate"/> supplies the validation. Every validation checks
/// the whole model; issues find their controls through the validator's <see cref="IValidationPathResolver{T}"/>, so a
/// control bound to <c>line.Sku</c> inside a loop shows the issues of <c>Lines[2].Sku</c>. Issues that no control shows
/// (rules on the model as a whole, and on members no control is bound to) appear in <c>ValidationSummary</c> or
/// Headless's <c>FormErrorSummary</c>.
/// </para>
/// <para>
/// Messages are formatted with the registered <see cref="IValidationMessageFormatter"/>, if any, in
/// <see cref="CultureInfo.CurrentUICulture"/>. Inside an <c>EditForm</c> only errors are shown; read warnings
/// from <see cref="OnValidated"/>. Inside a Headless <c>Form</c>, warnings and info issues are reported as warnings.
/// </para>
/// </remarks>
public sealed partial class Validator<TModel> : ComponentBase, IDisposable
{
    private static readonly string s_modelName = typeof(TModel).ToString();

    private IAsyncValidator<TModel>? _validator;
    private IValidationPathResolver<TModel>? _resolver;
    private IValidationMessageFormatter? _formatter;
    private EditContextBinding? _editContextBinding;
#if NET11_0_OR_GREATER
    private IDisposable? _formRegistration;
#endif
    private EditContext? _boundEditContext;
    private bool _disposed;

    /// <summary>Gets or sets the model to validate.</summary>
    /// <value>
    /// The model. Required inside a Headless <c>Form</c>; inside an <c>EditForm</c>, defaults to the form's model.
    /// </value>
    [Parameter]
    public TModel? Model { get; set; }

    /// <summary>Gets or sets the validation to run instead of the registered validator's default.</summary>
    /// <value>
    /// A function that validates the model, such as one that applies rule sets:
    /// <c>(order, ct) =&gt; new(validator.Validate(order, OrderValidator.Sets.Default | OrderValidator.Sets.Create))</c>;
    /// <see langword="null"/> to call <see cref="IAsyncValidator{T}.ValidateAsync"/> on the registered validator.
    /// </value>
    [Parameter]
    public Func<TModel, CancellationToken, ValueTask<ValidationResult>>? Validate { get; set; }

    /// <summary>Gets or sets a callback that receives every completed validation's result, warnings included.</summary>
    /// <value>The callback.</value>
    [Parameter]
    public EventCallback<ValidationResult> OnValidated { get; set; }

    [CascadingParameter]
    private EditContext? CascadedEditContext { get; set; }

    [Inject]
    private IServiceProvider Services { get; set; } = default!;

    /// <summary>Validates the enclosing <c>EditForm</c> and waits for asynchronous rules.</summary>
    /// <returns>A task whose result is <see langword="true"/> when the form is valid.</returns>
    /// <remarks>
    /// On .NET 10, call this from <c>OnSubmit</c> when rules can suspend. Synchronous validation treats
    /// a pending check as invalid. On .NET 11, <c>OnValidSubmit</c> already waits for asynchronous rules.
    /// </remarks>
    /// <exception cref="InvalidOperationException">The validator is not attached to an <c>EditForm</c>.</exception>
    public Task<bool> ValidateEditContextAsync() =>
        (_editContextBinding ?? throw new InvalidOperationException("ValidateEditContextAsync requires an EditForm.")).ValidateAsync();

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
#if NET11_0_OR_GREATER
        _formRegistration?.Dispose();
#endif
        _editContextBinding?.Dispose();
    }

    /// <inheritdoc />
    protected override void OnInitialized()
    {
        _validator = Services.GetService<IAsyncValidator<TModel>>();
        _resolver = _validator as IValidationPathResolver<TModel>;
        _formatter = Services.GetService<IValidationMessageFormatter>();
    }

    /// <inheritdoc />
    /// <exception cref="InvalidOperationException">
    /// The component is in neither an <c>EditForm</c> nor a Headless <c>Form</c>, no validator is registered for
    /// <typeparamref name="TModel"/>, or the form changed.
    /// </exception>
    protected override void OnParametersSet()
    {
        if (_validator is null && Validate is null)
        {
            throw new InvalidOperationException(
                "No IAsyncValidator<" + s_modelName + "> is registered. Call AddIodineValidators(), or set the Validate parameter.");
        }

        if (TryAttachToForm())
        {
            return;
        }

        if (CascadedEditContext is null)
        {
            throw new InvalidOperationException(
                "Validator<" + s_modelName + "> must be placed inside an EditForm"
                + (SupportsHeadlessForm ? " or an Iodine.Headless.Blazor Form." : "."));
        }

        if (_boundEditContext is null)
        {
            _boundEditContext = CascadedEditContext;
            _editContextBinding = new EditContextBinding(this, CascadedEditContext);
        }
        else if (!ReferenceEquals(_boundEditContext, CascadedEditContext))
        {
            throw new InvalidOperationException(
                "Validator<" + s_modelName + "> doesn't support changing the EditContext. Key the EditForm to replace the component.");
        }
    }

    private TModel ResolveModel()
    {
        if (Model is { } model)
        {
            return model;
        }

        if (_boundEditContext?.Model is TModel fromContext)
        {
            return fromContext;
        }

        throw new InvalidOperationException(
            "Validator<" + s_modelName + "> has no model: set the Model parameter"
            + (_boundEditContext is null ? "." : ", or give the EditForm a model of type " + s_modelName + "."));
    }

    private ValueTask<ValidationResult> RunAsync(TModel model, CancellationToken cancellationToken) =>
        Validate is { } validate ? validate(model, cancellationToken) : _validator!.ValidateAsync(model, cancellationToken);

    private async Task ObserveAsync(Task pending)
    {
        try
        {
            await pending;
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception exception)
        {
            await DispatchExceptionAsync(exception);
        }
    }

    private Task NotifyValidatedAsync(ValidationResult result) =>
        OnValidated.HasDelegate ? OnValidated.InvokeAsync(result) : Task.CompletedTask;

    private string Format(in ValidationError error) => error.FormatMessage(_formatter, CultureInfo.CurrentUICulture);

    private bool TryGetField(TModel model, in ValidationError error, out FieldIdentifier field)
    {
        field = default;
        if (_resolver is null
            || !_resolver.TryResolvePath(model, error.Path, out object? owner, out string? member)
            || member.Length == 0
            || owner.GetType().IsValueType)
        {
            return false;
        }

        field = new FieldIdentifier(owner, member);
        return true;
    }

    private sealed class EditContextBinding : IDisposable
    {
        private readonly Validator<TModel> _owner;
        private readonly EditContext _context;
        private readonly ValidationMessageStore _store;
        private readonly HashSet<FieldIdentifier> _pendingFields = [];
        private Dictionary<FieldIdentifier, List<string>> _shown = [];
        private CancellationTokenSource? _formPass;
        private int _formVersion;
        private int _fieldVersion;
#if !NET11_0_OR_GREATER
        private Task _validation = Task.CompletedTask;
        private bool _awaitingSubmit;
        private CancellationTokenSource? _fieldPass;
#endif

        public EditContextBinding(Validator<TModel> owner, EditContext context)
        {
            _owner = owner;
            _context = context;
            _store = new ValidationMessageStore(context);
            context.OnValidationRequested += OnValidationRequested;
            context.OnFieldChanged += OnFieldChanged;
        }

        public void Dispose()
        {
            _context.OnValidationRequested -= OnValidationRequested;
            _context.OnFieldChanged -= OnFieldChanged;
            _formPass?.Cancel();
            _formPass?.Dispose();
#if !NET11_0_OR_GREATER
            _fieldPass?.Cancel();
            _fieldPass?.Dispose();
#endif
            _store.Clear();
            _context.NotifyValidationStateChanged();
        }

        public async Task<bool> ValidateAsync()
        {
#if NET11_0_OR_GREATER
            return await _context.ValidateAsync();
#else
            _awaitingSubmit = true;
            try
            {
                _context.Validate();
            }
            finally
            {
                _awaitingSubmit = false;
            }

            int version = _formVersion;
            await _validation;
            return !_owner._disposed && version == _formVersion && !_context.GetValidationMessages().Any();
#endif
        }

        private void OnValidationRequested(object? sender, ValidationRequestedEventArgs args)
        {
#if NET11_0_OR_GREATER
            if (!ReferenceEquals(args, ValidationRequestedEventArgs.Empty))
            {
                args.AddAsyncValidator(ValidateFormAsync);
                return;
            }
#endif
            _formPass?.Cancel();
            _formPass?.Dispose();
            _formPass = new CancellationTokenSource();
            var form = new FieldIdentifier(_context.Model, string.Empty);
            _store.Clear(form);
            _store.Add(form, "Validation is in progress.");
            Task validation = ValidateFormAsync(_formPass.Token);
#if !NET11_0_OR_GREATER
            _validation = validation;
            if (_awaitingSubmit)
            {
                return;
            }
#endif
            _ = _owner.ObserveAsync(validation);
        }

        private async Task ValidateFormAsync(CancellationToken cancellationToken)
        {
            int version = ++_formVersion;
            while (true)
            {
                int edit = _fieldVersion;
                TModel model = _owner.ResolveModel();
                ValidationResult result = await _owner.RunAsync(model, cancellationToken);
                if (cancellationToken.IsCancellationRequested || version != _formVersion || _owner._disposed)
                {
                    return;
                }

                if (edit == _fieldVersion)
                {
                    ++_fieldVersion;
                    _pendingFields.Clear();
                    Show(Collect(model, result), null);
                    await _owner.NotifyValidatedAsync(result);
                    return;
                }
            }
        }

        private void OnFieldChanged(object? sender, FieldChangedEventArgs args)
        {
            FieldIdentifier field = args.FieldIdentifier;
#if NET11_0_OR_GREATER
            _context.RegisterAsyncFieldValidator(field, cancellationToken => ValidateFieldAsync(field, cancellationToken));
#else
            _fieldPass?.Cancel();
            _fieldPass?.Dispose();
            _fieldPass = new CancellationTokenSource();
            _ = _owner.ObserveAsync(ValidateFieldAsync(field, _fieldPass.Token));
#endif
        }

        private async Task ValidateFieldAsync(FieldIdentifier field, CancellationToken cancellationToken)
        {
            int version = _formVersion;
            int edit = ++_fieldVersion;
            _pendingFields.Add(field);
            TModel model = _owner.ResolveModel();
            ValidationResult result = await _owner.RunAsync(model, cancellationToken);
            if (cancellationToken.IsCancellationRequested || version != _formVersion || edit != _fieldVersion || _owner._disposed)
            {
                return;
            }

            Show(Collect(model, result), _pendingFields);
            await _owner.NotifyValidatedAsync(result);
        }

        private Dictionary<FieldIdentifier, List<string>> Collect(TModel model, ValidationResult result)
        {
            var messages = new Dictionary<FieldIdentifier, List<string>>();
            var formLevel = new FieldIdentifier(_context.Model, string.Empty);
            foreach (ValidationError error in result.Errors)
            {
                if (error.Severity != Severity.Error)
                {
                    continue;
                }

                FieldIdentifier key = _owner.TryGetField(model, error, out FieldIdentifier field) ? field : formLevel;
                if (!messages.TryGetValue(key, out List<string>? list))
                {
                    list = [];
                    messages[key] = list;
                }

                list.Add(_owner.Format(error));
            }

            return messages;
        }

        private void Show(Dictionary<FieldIdentifier, List<string>> reported, HashSet<FieldIdentifier>? scope)
        {
            Dictionary<FieldIdentifier, List<string>> next;
            if (scope is null)
            {
                next = reported;
            }
            else
            {
                next = [];
                foreach (KeyValuePair<FieldIdentifier, List<string>> shown in _shown)
                {
                    if (scope.Contains(shown.Key) || !reported.TryGetValue(shown.Key, out List<string>? still))
                    {
                        continue;
                    }

                    List<string> kept = shown.Value.FindAll(still.Contains);
                    if (kept.Count != 0)
                    {
                        next[shown.Key] = kept;
                    }
                }

                foreach (FieldIdentifier field in scope)
                {
                    if (reported.TryGetValue(field, out List<string>? own))
                    {
                        next[field] = own;
                    }
                }

                scope.Clear();
            }

            _shown = next;
            _store.Clear();
            foreach (KeyValuePair<FieldIdentifier, List<string>> entry in next)
            {
                _store.Add(entry.Key, entry.Value);
            }

            _context.NotifyValidationStateChanged();
        }
    }
}
