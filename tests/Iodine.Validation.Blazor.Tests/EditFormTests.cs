using Iodine.Validation;
using Iodine.Validation.Blazor;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.DependencyInjection;

namespace BlazorTests;

public sealed class EditFormTests : IDisposable
{
    private readonly BunitContext _context = new();
    private readonly Line _first = new() { Sku = "A" };
    private readonly Line _second = new() { Sku = "" };
    private readonly Order _order;
    private readonly EditContext _editContext;
    private int _validations;
    private ValidationResult? _lastResult;

    public EditFormTests()
    {
        _context.Services.AddIodineValidators();
        _order = new Order { Name = "", Email = "ann@example.com", Lines = [_first, _second], Start = 2, End = 1 };
        _editContext = new EditContext(_order);
    }

    public void Dispose() => _context.Dispose();

    [Fact]
    public async Task Submission_shows_each_error_on_the_member_it_was_reported_on()
    {
        IRenderedComponent<EditFormScenario> cut = Render();

        bool valid = await ValidateAsync(cut);

        valid.Should().BeFalse();
        Messages(_order, nameof(Order.Name)).Should().ContainSingle().Which.Should().Contain("Name");
        Messages(_second, nameof(Line.Sku)).Should().ContainSingle();
        Messages(_first, nameof(Line.Sku)).Should().BeEmpty();
        Messages(_order, "").Should().BeEmpty("rules on the whole model are skipped while a property is invalid");
    }

    [Fact]
    public async Task A_rule_on_the_whole_model_goes_to_the_form()
    {
        Fix();
        _order.Start = 2;
        IRenderedComponent<EditFormScenario> cut = Render();

        await ValidateAsync(cut);

        Messages(_order, "").Should().Equal("End must not be before start.");
        cut.Find(".validation-errors").TextContent.Should().Contain("End must not be before start.");
    }

    [Fact]
    public async Task An_async_rule_blocks_the_submission_until_it_completes()
    {
        Fix();
        _order.Email = "taken@example.com";
        IRenderedComponent<EditFormScenario> cut = Render();

        bool valid = await ValidateAsync(cut);

        valid.Should().BeFalse();
        Messages(_order, nameof(Order.Email)).Should().ContainSingle().Which.Should().Contain("taken");
    }

    [Fact]
    public async Task A_valid_model_submits()
    {
        Fix();
        IRenderedComponent<EditFormScenario> cut = Render();

        bool valid = await ValidateAsync(cut);

        valid.Should().BeTrue();
        _editContext.GetValidationMessages().Should().BeEmpty();
    }

    [Fact]
    public async Task A_field_change_shows_that_field_only_and_retires_messages_no_longer_reported()
    {
        IRenderedComponent<EditFormScenario> cut = Render();
        var name = new FieldIdentifier(_order, nameof(Order.Name));

        await ChangeAsync(cut, name);

        Messages(_order, nameof(Order.Name)).Should().ContainSingle();
        Messages(_second, nameof(Line.Sku)).Should().BeEmpty("a change of Name doesn't raise errors on fields the user hasn't reached");

        await ValidateAsync(cut);
        Messages(_second, nameof(Line.Sku)).Should().ContainSingle();

        _second.Sku = "B";
        _order.Start = 0;
        await ChangeAsync(cut, name);

        Messages(_order, nameof(Order.Name)).Should().ContainSingle();
        Messages(_second, nameof(Line.Sku)).Should().BeEmpty("a complete validation retires what it no longer reports");
        Messages(_order, "").Should().BeEmpty();
    }

    [Fact]
    public async Task Warnings_reach_OnValidated_but_not_the_EditContext()
    {
        Fix();
        _order.Name = "A name that is far too long";
        IRenderedComponent<EditFormScenario> cut = Render();

        bool valid = await ValidateAsync(cut);

        valid.Should().BeTrue();
        _lastResult.Should().NotBeNull();
        ValidationError warning = _lastResult!.Value.Errors.ToArray().Should().ContainSingle().Which;
        warning.Path.Should().Be("Name");
        warning.Severity.Should().Be(Severity.Warning);
    }

    [Fact]
    public async Task Validate_replaces_the_default_validation()
    {
        IRenderedComponent<EditFormScenario> cut = Render(p => p.Add(
            x => x.Validate,
            (order, _) => new ValueTask<ValidationResult>(default(ValidationResult))));

        bool valid = await ValidateAsync(cut);

        valid.Should().BeTrue();
    }

    [Fact]
    public async Task An_issue_on_a_member_without_a_control_goes_to_the_form()
    {
        Fix();
        _order.Notes = "far too long";
        IRenderedComponent<EditFormScenario> cut = Render();

        await ValidateAsync(cut);

        Messages(_order, nameof(Order.Notes)).Should().ContainSingle();
        cut.Find(".validation-errors").TextContent.Should().Contain("Notes");
    }

    [Fact]
    public void Without_a_registered_validator_it_says_what_to_register()
    {
        using var bare = new BunitContext();
        Action render = () => bare.Render<EditFormScenario>(p => p.Add(x => x.Context, _editContext));

        render.Should().Throw<InvalidOperationException>().WithMessage("*AddIodineValidators()*");
    }

    [Fact]
    public void Outside_a_form_it_says_where_it_belongs()
    {
        Action render = () => _context.Render<Iodine.Validation.Blazor.Validator<Order>>(p => p.Add(x => x.Model, _order));

        render.Should().Throw<InvalidOperationException>().WithMessage("*EditForm*");
    }

    [Fact]
    public async Task Submit_must_not_save_while_validation_is_pending()
    {
        var pending = new TaskCompletionSource<ValidationResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var cut = Render(p => p.Add(x => x.Validate, (_, _) =>
        {
            started.SetResult();
            return new ValueTask<ValidationResult>(pending.Task);
        }));

        Task submit = cut.Find("form").SubmitAsync();
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);
#if !NET11_0_OR_GREATER
        await submit;
#endif
        cut.Instance.Saved.Should().BeFalse();
        pending.SetResult(await OrderValidator.Instance.ValidateAsync(_order, cancellationToken: Xunit.TestContext.Current.CancellationToken));
        await submit;
        await WaitForValidationAsync(0);
        _editContext.GetValidationMessages().Should().NotBeEmpty();
        cut.Instance.Saved.Should().BeFalse();
    }

    [Fact]
    public async Task Earlier_field_result_must_not_remove_a_newer_error_on_a_different_field()
    {
        Fix();
        var pending = new TaskCompletionSource<ValidationResult>();
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        int calls = 0;

        ValueTask<ValidationResult> Validate(Order order, CancellationToken token)
        {
            if (++calls > 1)
            {
                return OrderValidator.Instance.ValidateAsync(order, cancellationToken: token);
            }

            started.SetResult();
            return new ValueTask<ValidationResult>(pending.Task);
        }

        var cut = Render(p => p.Add(x => x.Validate, Validate));
        await cut.InvokeAsync(() => _editContext.NotifyFieldChanged(new FieldIdentifier(_order, nameof(Order.Email))));
        await started.Task.WaitAsync(TimeSpan.FromSeconds(2), Xunit.TestContext.Current.CancellationToken);
        _order.Name = "";
        await ChangeAsync(cut, new FieldIdentifier(_order, nameof(Order.Name)));
        Messages(_order, nameof(Order.Name)).Should().ContainSingle();
        await cut.InvokeAsync(() => pending.SetResult(default));
        Messages(_order, nameof(Order.Name)).Should().ContainSingle("the old valid result predates the name edit");
        _validations.Should().Be(1);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Awaited_submit_saves_only_after_a_valid_result(bool valid)
    {
        if (valid)
        {
            Fix();
        }

        var pending = new TaskCompletionSource<ValidationResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var cut = Render(p => p.Add(x => x.AwaitSubmit, true).Add(x => x.Validate, (_, _) =>
        {
            started.SetResult();
            return new ValueTask<ValidationResult>(pending.Task);
        }));

        Task submit = cut.Find("form").SubmitAsync();
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);
        cut.Instance.Saved.Should().BeFalse();
        pending.SetResult(await OrderValidator.Instance.ValidateAsync(_order, cancellationToken: Xunit.TestContext.Current.CancellationToken));
        await submit;

        cut.Instance.Saved.Should().Be(valid);
        _editContext.GetValidationMessages().Any().Should().Be(!valid);
        _validations.Should().Be(1);
    }

    [Fact]
    public async Task An_immediate_success_still_runs_OnValidSubmit()
    {
        var cut = Render(p => p.Add(x => x.Validate, (_, _) => new ValueTask<ValidationResult>(default(ValidationResult))));

        await cut.Find("form").SubmitAsync();

        cut.Instance.Saved.Should().BeTrue();
    }

    [Fact]
    public async Task Editing_while_submitting_rechecks_the_latest_values_before_saving()
    {
        Fix();
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var pending = new TaskCompletionSource<ValidationResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        var cut = Render(p => p.Add(x => x.AwaitSubmit, true).Add(x => x.Validate, (order, token) =>
        {
            if (started.TrySetResult())
            {
                return new ValueTask<ValidationResult>(pending.Task);
            }

            return OrderValidator.Instance.ValidateAsync(order, cancellationToken: token);
        }));

        Task submit = cut.Find("form").SubmitAsync();
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);
        _order.Name = "";
        await cut.InvokeAsync(() => _editContext.NotifyFieldChanged(new FieldIdentifier(_order, nameof(Order.Name))));
        pending.SetResult(default);
        await submit;

        cut.Instance.Saved.Should().BeFalse();
        Messages(_order, nameof(Order.Name)).Should().ContainSingle();
    }

    [Fact]
    public async Task Awaited_submit_respects_messages_from_other_validators()
    {
        Fix();
        var other = new ValidationMessageStore(_editContext);
        _editContext.OnValidationRequested += (_, _) => other.Add(_editContext.Field(nameof(Order.Email)), "Blocked");
        var cut = Render(p => p.Add(x => x.AwaitSubmit, true));

        await cut.Find("form").SubmitAsync();

        cut.Instance.Saved.Should().BeFalse();
        _editContext.GetValidationMessages().Should().Equal("Blocked");
    }

    private IRenderedComponent<EditFormScenario> Render(Action<ComponentParameterCollectionBuilder<EditFormScenario>>? configure = null) =>
        _context.Render<EditFormScenario>(p =>
        {
            p.Add(x => x.Context, _editContext);
            p.Add(x => x.OnResult, result =>
            {
                _lastResult = result;
                _validations++;
            });
            configure?.Invoke(p);
        });

    private void Fix()
    {
        _order.Name = "Ann";
        _second.Sku = "B";
        _order.Start = 0;
    }

    private IEnumerable<string> Messages(object owner, string member) =>
        _editContext.GetValidationMessages(new FieldIdentifier(owner, member));

    private async Task<bool> ValidateAsync(IRenderedComponent<EditFormScenario> cut)
    {
#if NET11_0_OR_GREATER
        return await cut.InvokeAsync(() => _editContext.ValidateAsync());
#else
        int before = _validations;
        await cut.InvokeAsync(() => _editContext.Validate());
        await WaitForValidationAsync(before);
        return !_editContext.GetValidationMessages().Any();
#endif
    }

    private async Task ChangeAsync(IRenderedComponent<EditFormScenario> cut, FieldIdentifier field)
    {
        int before = _validations;
        await cut.InvokeAsync(() => _editContext.NotifyFieldChanged(field));
        await WaitForValidationAsync(before);
    }

    private async Task WaitForValidationAsync(int before)
    {
        for (int i = 0; i < 200 && _validations == before; i++)
        {
            await Task.Delay(10, Xunit.TestContext.Current.CancellationToken);
        }

        _validations.Should().BeGreaterThan(before, "the validation completes");
    }
}
