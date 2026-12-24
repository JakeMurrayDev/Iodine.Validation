using System.Threading.Tasks.Sources;

namespace Iodine.Validation.Verification;

internal sealed class ControlledRule : IValueTaskSource<bool>
{
    private ManualResetValueTaskSourceCore<bool> _source;

    public CancellationToken Token { get; private set; }

    public int Starts { get; private set; }

    public int Reads { get; private set; }

    public Exception? Failure { get; private set; }

    public static ValueTask<bool> Start(ControlledRule rule, CancellationToken cancellationToken)
    {
        rule.Starts++;
        rule.Token = cancellationToken;
        return new ValueTask<bool>(rule, rule._source.Version);
    }

    public void Complete(Outcome outcome)
    {
        Failure = outcome switch
        {
            Outcome.Pass or Outcome.Fail => null,
            Outcome.Fault => new InvalidOperationException(),
            Outcome.IndependentCancellation => new OperationCanceledException(new CancellationToken(canceled: true)),
            Outcome.RespondToCancellation when Token.IsCancellationRequested => new OperationCanceledException(Token),
            _ => throw new InvalidOperationException("Illegal completion " + outcome),
        };

        if (Failure is null)
        {
            _source.SetResult(outcome == Outcome.Pass);
        }
        else
        {
            _source.SetException(Failure);
        }
    }

    public bool GetResult(short token)
    {
        Reads++;
        return _source.GetResult(token);
    }

    public ValueTaskSourceStatus GetStatus(short token) => _source.GetStatus(token);

    public void OnCompleted(Action<object?> continuation, object? state, short token, ValueTaskSourceOnCompletedFlags flags) =>
        _source.OnCompleted(continuation, state, token, flags);
}

internal sealed record Batch(ControlledRule[] Items)
{
    public ControlledRule First => Items[0];

    public ControlledRule Second => Items[1];

    public ControlledRule Third => Items[2];
}

[Validator(AsyncExecution = AsyncExecution.Parallel, StopOnFirstFailure = true)]
internal sealed partial class FailFastValidator : Validator<Batch>
{
    static void Rules(RuleSet<Batch> r)
    {
        r.RuleFor(x => x.First).MustAsync(ControlledRule.Start);
        r.RuleFor(x => x.Second).MustAsync(ControlledRule.Start).WithSeverity(Severity.Warning);
        r.RuleFor(x => x.Third).MustAsync(ControlledRule.Start);
    }
}

[Validator]
internal sealed partial class WindowValidator : Validator<Batch>
{
    static void Rules(RuleSet<Batch> r) => r.RuleForEach(x => x.Items).MustAsync(ControlledRule.Start).InParallel(2);
}
