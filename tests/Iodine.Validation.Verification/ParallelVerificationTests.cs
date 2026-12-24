namespace Iodine.Validation.Verification;

public class ParallelVerificationTests
{
    [Fact]
    public Task Fail_fast_obeys_declaration_order_and_preserves_independent_cancellation() =>
        Verify(new ParallelModel(3, 3, FailFast: true, WarningIndex: 1), FailFastValidator.Instance,
            ["First", "Second", "Third"], expectedTraces: 410);

    [Fact]
    public async Task Caller_cancellation_already_observed_by_a_rule_survives_a_later_stop()
    {
        using var caller = new CancellationTokenSource();
        var batch = new Batch([new(), new(), new()]);
        ValueTask<ValidationResult> pending = FailFastValidator.Instance.ValidateAsync(batch, cancellationToken: caller.Token);

        await caller.CancelAsync();
        batch.Third.Complete(Outcome.RespondToCancellation);
        batch.First.Complete(Outcome.Fail);
        batch.Second.Complete(Outcome.Pass);

        Exception? error = await Record.ExceptionAsync(async () => await pending);
        error.Should().BeSameAs(batch.Third.Failure);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 4)]
    [InlineData(2, 32)]
    [InlineData(3, 192)]
    [InlineData(4, 1280)]
    public Task Window_respects_capacity_and_drains_in_element_order(int count, int expectedTraces) =>
        Verify(new ParallelModel(count, 2, FailFast: false), WindowValidator.Instance,
            [.. Enumerable.Range(0, count).Select(i => $"Items[{i}]")], expectedTraces);

    private static async Task Verify(ParallelModel model, IAsyncValidator<Batch> validator, string[] paths, int expectedTraces)
    {
        int explored = 0;
        foreach (Completion[] trace in model.Traces())
        {
            try
            {
                await Replay(model, validator, paths, trace);
            }
            catch (Exception exception)
            {
                string steps = string.Join(", ", trace.Select(c => $"{c.Index}={c.Outcome}"));
                throw new Xunit.Sdk.XunitException($"{model}, trace [{steps}]", exception);
            }

            explored++;
        }

        explored.Should().Be(expectedTraces);
    }

    private static async Task Replay(ParallelModel model, IAsyncValidator<Batch> validator, string[] paths, Completion[] trace)
    {
        var batch = new Batch([.. Enumerable.Range(0, model.Count).Select(_ => new ControlledRule())]);
        var outcomes = new Outcome[model.Count];
        ValueTask<ValidationResult> pending = validator.ValidateAsync(batch, TestContext.Current.CancellationToken);

        CheckProgress();
        foreach (Completion step in trace)
        {
            outcomes[step.Index] = step.Outcome;
            batch.Items[step.Index].Complete(step.Outcome);
            CheckProgress();
        }

        int firstException = Array.FindIndex(outcomes, o => o is Outcome.Fault or Outcome.IndependentCancellation);
        if (firstException >= 0)
        {
            Exception? error = await Record.ExceptionAsync(async () => await pending);
            error.Should().BeSameAs(batch.Items[firstException].Failure);
            return;
        }

        ValidationResult result = await pending;
        int[] issues = [.. model.Issues(outcomes)];
        result.IsValid.Should().Be(issues.All(i => i == model.WarningIndex));
        result.Errors.ToArray().Select(e => (e.Path, e.Severity)).Should()
            .Equal(issues.Select(i => (paths[i], i == model.WarningIndex ? Severity.Warning : Severity.Error)));

        void CheckProgress()
        {
            int started = model.Started(outcomes);
            bool stopped = model.Stopped(outcomes);
            for (int i = 0; i < batch.Items.Length; i++)
            {
                ControlledRule rule = batch.Items[i];
                rule.Starts.Should().Be(i < started ? 1 : 0, "rule {0} must start inside the window", i);
                rule.Reads.Should().Be(outcomes[i] == Outcome.Pending ? 0 : 1, "rule {0} must be consumed once", i);
                rule.Token.IsCancellationRequested.Should().Be(stopped, "rule {0} must observe the stop decision", i);
            }

            pending.IsCompleted.Should().Be(!outcomes.Contains(Outcome.Pending), "the scope must drain all started work");
        }
    }
}
