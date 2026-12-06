namespace Iodine.Validation.Tests.Async;

public class AsyncValidationTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static Signup ValidSignup() => new("ada@example.com", "Ada", "GB123", new Location("Leeds", "6AB"), ["a", "b"], 30);

    private static string[] Paths(ValidationResult result)
    {
        var paths = new string[result.Errors.Length];
        for (int i = 0; i < paths.Length; i++)
        {
            paths[i] = result.Errors[i].Path;
        }

        return paths;
    }

    [Fact]
    public async Task Valid_input_runs_every_async_rule_with_the_callers_token()
    {
        ScriptContext script = Script.Begin();
        using var cancellation = new CancellationTokenSource();

        ValueTask<ValidationResult> pending = SignupValidator.Instance.ValidateAsync(ValidSignup(), cancellationToken: cancellation.Token);

        pending.IsCompletedSuccessfully.Should().BeTrue();
        ValidationResult result = await pending;
        result.IsValid.Should().BeTrue();
        script.Calls.Should().Equal("EmailIsFree", "VatIsValid", "PostCodeExists", "SkuExists:a", "SkuExists:b");
        script.Tokens.Should().Equal(script.Calls);
    }

    [Fact]
    public async Task A_sync_error_skips_async_rules_except_those_marked_EvenIfInvalid()
    {
        ScriptContext script = Script.Begin();

        ValidationResult result = await SignupValidator.Instance.ValidateAsync(ValidSignup() with { Name = "", Vat = "FR1" }, cancellationToken: Ct);

        Paths(result).Should().Equal("Name", "Vat");
        result.Errors[1].Code.Should().Be("VatValid");
        script.Calls.Should().Equal("VatIsValid");
    }

    [Fact]
    public async Task A_sync_error_in_a_child_skips_async_rules_everywhere_after_it()
    {
        ScriptContext script = Script.Begin();

        ValidationResult result = await SignupValidator.Instance.ValidateAsync(ValidSignup() with { Location = new Location("", "6AB") }, cancellationToken: Ct);

        Paths(result).Should().Equal("Location.City");
        script.Calls.Should().Equal("EmailIsFree", "VatIsValid");
    }

    [Fact]
    public async Task Warnings_and_async_failures_do_not_skip_later_async_rules()
    {
        ScriptContext script = Script.Begin();

        ValidationResult result = await SignupValidator.Instance.ValidateAsync(ValidSignup() with { Email = Registry.Taken, Age = 10, Skus = ["missing", "a"] }, cancellationToken: Ct);

        Paths(result).Should().Equal("Age", "Email", "Skus[0]");
        result.Errors[0].Severity.Should().Be(Severity.Warning);
        result.Errors[1].FormatMessage().Should().Be("Email is already registered.");
        script.Calls.Should().Equal("EmailIsFree", "VatIsValid", "PostCodeExists", "SkuExists:missing", "SkuExists:a");
    }

    [Fact]
    public async Task Async_rule_arguments_reach_the_rule_and_the_message()
    {
        Script.Begin();

        ValidationResult result = await SignupValidator.Instance.ValidateAsync(ValidSignup() with { Location = new Location("Leeds", "7AB") }, cancellationToken: Ct);

        Paths(result).Should().Equal("Location.PostCode");
        result.Errors[0].FormatMessage().Should().Be("PostCode must start with 6.");
    }

    [Fact]
    public async Task InParallel_never_exceeds_its_degree_and_keeps_element_order()
    {
        ScriptContext script = Script.Begin(ScriptMode.Delayed);
        Signup signup = ValidSignup() with { Skus = ["a", "missing", "b", "missing", "c", "d"] };

        ValidationResult result = await SignupValidator.Instance.ValidateAsync(signup, cancellationToken: Ct);

        Paths(result).Should().Equal("Skus[1]", "Skus[3]");
        script.MaxPending.Should().Be(2);
    }

    [Fact]
    public async Task Parallel_block_starts_every_rule_before_awaiting_and_reports_in_declaration_order()
    {
        ScriptContext script = Script.Begin(ScriptMode.Manual);
        Signup signup = ValidSignup() with { Email = Registry.Taken, Vat = "FR1", Location = new Location("Leeds", "7AB") };

        ValueTask<ValidationResult> pending = ParallelSignupValidator.Instance.ValidateAsync(signup, cancellationToken: Ct);

        script.CallsSnapshot().Should().Equal("EmailIsFree", "VatIsValid", "PostCodeExists");
        script.Pending.Should().Be(3);
        script.Manual("PostCodeExists").SetResult(false);
        script.Manual("VatIsValid").SetResult(false);
        script.Manual("EmailIsFree").SetResult(false);
        ValidationResult result = await pending;

        Paths(result).Should().Equal("Email", "Vat", "Location.PostCode");
    }

    [Fact]
    public async Task Parallel_block_is_skipped_after_a_sync_error()
    {
        ScriptContext script = Script.Begin(ScriptMode.Manual);

        ValueTask<ValidationResult> pending = ParallelSignupValidator.Instance.ValidateAsync(ValidSignup() with { Name = "" }, cancellationToken: Ct);

        pending.IsCompletedSuccessfully.Should().BeTrue();
        Paths(await pending).Should().Equal("Name");
        script.Calls.Should().BeEmpty();
    }

    [Fact]
    public async Task StopOnFirstFailure_cancels_the_rules_still_running()
    {
        ScriptContext script = Script.Begin(ScriptMode.Manual);

        ValueTask<ValidationResult> pending = FailFastSignupValidator.Instance.ValidateAsync(ValidSignup() with { Email = Registry.Taken }, cancellationToken: Ct);

        script.CallsSnapshot().Should().Equal("EmailIsFree", "VatIsValid");
        script.Manual("EmailIsFree").SetResult(false);
        ValidationResult result = await pending;

        Paths(result).Should().Equal("Email");
        script.Pending.Should().Be(0);
    }

    [Fact]
    public async Task StopOnFirstFailure_still_reports_a_later_failure_when_earlier_rules_pass()
    {
        ScriptContext script = Script.Begin(ScriptMode.Manual);

        ValueTask<ValidationResult> pending = FailFastSignupValidator.Instance.ValidateAsync(ValidSignup() with { Vat = "FR1" }, cancellationToken: Ct);

        script.Manual("VatIsValid").SetResult(false);
        script.Manual("EmailIsFree").SetResult(true);

        Paths(await pending).Should().Equal("Vat");
    }

    [Fact]
    public async Task Cancellation_by_the_caller_surfaces_as_OperationCanceledException()
    {
        Script.Begin(ScriptMode.Manual);
        using var cancellation = new CancellationTokenSource();

        ValueTask<ValidationResult> pending = ParallelSignupValidator.Instance.ValidateAsync(ValidSignup(), cancellationToken: cancellation.Token);
        await cancellation.CancelAsync();

        Func<Task> act = async () => await pending;
        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    [Fact]
    public async Task An_exception_from_an_async_rule_propagates_after_the_others_finish()
    {
        ScriptContext script = Script.Begin(ScriptMode.Manual);

        ValueTask<ValidationResult> pending = ParallelSignupValidator.Instance.ValidateAsync(ValidSignup(), cancellationToken: Ct);

        script.Manual("EmailIsFree").SetException(new InvalidOperationException("boom"));
        script.Manual("VatIsValid").SetResult(true);
        script.Manual("PostCodeExists").SetResult(true);

        Func<Task> act = async () => await pending;
        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("boom");
        script.Pending.Should().Be(0);
    }

    [Fact]
    public async Task Includes_and_rule_sets_carry_async_rules()
    {
        ScriptContext script = Script.Begin();
        var location = new Location("Nowhere", "7AB");

        ValidationResult defaults = await StrictLocationValidator.Instance.ValidateAsync(location, cancellationToken: Ct);
        ValidationResult remote = await StrictLocationValidator.Instance.ValidateAsync(location, StrictLocationValidator.Sets.Remote, cancellationToken: Ct);
        ValidationResult both = await StrictLocationValidator.Instance.ValidateAsync(location, StrictLocationValidator.Sets.Default | StrictLocationValidator.Sets.Remote, cancellationToken: Ct);

        Paths(defaults).Should().Equal("City");
        Paths(remote).Should().Equal("City");
        remote.Errors[0].Code.Should().Be("MustAsync");
        Paths(both).Should().Equal("City");
        script.Calls.Should().Equal("RemoteCity");
    }

    [Fact]
    public async Task Included_async_rules_run_when_sync_rules_pass()
    {
        ScriptContext script = Script.Begin();

        ValidationResult result = await StrictLocationValidator.Instance.ValidateAsync(new Location("Leeds", "7AB"), cancellationToken: Ct);

        Paths(result).Should().Equal("PostCode");
        script.Calls.Should().Equal("PostCodeExists");
    }

    [Fact]
    public async Task IsValidAsync_and_TryValidateAsync_agree_with_ValidateAsync()
    {
        Script.Begin();

        (await SignupValidator.Instance.IsValidAsync(ValidSignup(), cancellationToken: Ct)).Should().BeTrue();
        (await SignupValidator.Instance.IsValidAsync(ValidSignup() with { Email = Registry.Taken }, cancellationToken: Ct)).Should().BeFalse();
        (await SignupValidator.Instance.IsValidAsync(ValidSignup() with { Age = 1 }, cancellationToken: Ct)).Should().BeTrue();

        ValidationResult<Signup> valid = await SignupValidator.Instance.TryValidateAsync(ValidSignup(), cancellationToken: Ct);
        valid.TryGetValidated(out Validated<Signup> proof).Should().BeTrue();
        proof.Value.Name.Should().Be("Ada");

        ValidationResult<Signup> invalid = await SignupValidator.Instance.TryValidateAsync(ValidSignup() with { Vat = "FR1" }, cancellationToken: Ct);
        invalid.IsValid.Should().BeFalse();
        invalid.TryGetValidated(out _).Should().BeFalse();
        Paths(invalid.Result).Should().Equal("Vat");
    }

    [Fact]
    public async Task Sync_validators_also_answer_through_IAsyncValidator()
    {
        IAsyncValidator<Location> validator = new SyncLocationValidator();

        ValueTask<ValidationResult> pending = validator.ValidateAsync(new Location("", "6AB"), cancellationToken: Ct);

        pending.IsCompletedSuccessfully.Should().BeTrue();
        Paths(await pending).Should().Equal("City");
        (await validator.IsValidAsync(new Location("Leeds", null), cancellationToken: Ct)).Should().BeTrue();
        (await validator.TryValidateAsync(new Location("Leeds", null), cancellationToken: Ct)).TryGetValidated(out _).Should().BeTrue();
    }

    [Fact]
    public void Async_validators_complete_synchronously_without_allocating_when_valid()
    {
        Script.Clear();
        Signup signup = ValidSignup();
        bool valid = false;

        AllocationAssert.NoAllocations(() =>
        {
            ValueTask<ValidationResult> pending = SignupValidator.Instance.ValidateAsync(signup, cancellationToken: Ct);
            valid = pending.IsCompletedSuccessfully && pending.Result.IsValid;
            ValueTask<bool> isValid = SignupValidator.Instance.IsValidAsync(signup, cancellationToken: Ct);
            valid &= isValid.IsCompletedSuccessfully && isValid.Result;
            ValueTask<ValidationResult> parallel = ParallelSignupValidator.Instance.ValidateAsync(signup, cancellationToken: Ct);
            valid &= parallel.IsCompletedSuccessfully && parallel.Result.IsValid;
        });

        valid.Should().BeTrue();
    }

    [Fact]
    public void Sync_validators_through_IAsyncValidator_do_not_allocate_when_valid()
    {
        IAsyncValidator<Location> validator = new SyncLocationValidator();
        var location = new Location("Leeds", "6AB");
        bool valid = false;

        AllocationAssert.NoAllocations(() =>
        {
            ValueTask<ValidationResult> pending = validator.ValidateAsync(location, cancellationToken: Ct);
            valid = pending.IsCompletedSuccessfully && pending.Result.IsValid;
            ValueTask<bool> isValid = validator.IsValidAsync(location, cancellationToken: Ct);
            valid &= isValid.Result;
        });

        valid.Should().BeTrue();
    }
}
