namespace Iodine.Validation.Verification;

internal sealed class Checks(int failures)
{
    public List<int> Calls { get; } = [];

    public bool Run(int rule)
    {
        Calls.Add(rule);
        return (failures & (1 << rule)) == 0;
    }

    public ValueTask<bool> RunAsync(int rule, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        return new(Run(rule));
    }
}

internal sealed record Request(Checks Checks);

[Validator]
internal sealed partial class RuleValidator : Validator<Request>
{
    static void Rules(RuleSet<Request> r)
    {
        r.RuleFor(x => x.Checks)
            .MustAsync((c, ct) => c.RunAsync(2, ct)).WithCode("First")
            .MustAsync((c, ct) => c.RunAsync(3, ct)).WithCode("Next");
        r.RuleFor(x => x.Checks)
            .Must(c => c.Run(0)).WithCode("Warning").WithSeverity(Severity.Warning)
            .Must(c => c.Run(1)).WithCode("Sync");
        r.RuleFor(x => x.Checks).Cascade(Cascade.Continue)
            .MustAsync((c, ct) => c.RunAsync(4, ct)).WithCode("Always")
            .MustAsync((c, ct) => c.RunAsync(5, ct)).WithCode("Continue")
            .EvenIfInvalid();
        r.RuleFor(x => x.Checks).MustAsync((c, ct) => c.RunAsync(6, ct)).WithCode("Last");
    }
}

public class RuleExecutionTests
{
    [Fact]
    public async Task Only_sync_errors_close_the_gate_and_cascade_is_local_to_each_chain()
    {
        string[] codes = ["Warning", "Sync", "First", "Next", "Always", "Continue", "Last"];
        CancellationToken token = TestContext.Current.CancellationToken;
        for (int mask = 0; mask < 1 << codes.Length; mask++)
        {
            bool Fails(int rule) => (mask & (1 << rule)) != 0;

            int[] calls = [.. Enumerable.Range(0, codes.Length).Where(rule => rule switch
            {
                2 or 6 => !Fails(1),
                3 => !Fails(1) && !Fails(2),
                _ => true,
            })];
            int[] issues = [.. calls.Where(Fails)];
            bool valid = issues.All(i => i == 0);

            var request = new Request(new Checks(mask));
            ValidationResult result = await RuleValidator.Instance.ValidateAsync(request, cancellationToken: token);

            request.Checks.Calls.Should().Equal(calls, "failure mask {0}", mask);
            result.Errors.ToArray().Select(e => e.Code).Should().Equal(issues.Select(i => codes[i]), "failure mask {0}", mask);
            result.IsValid.Should().Be(valid, "failure mask {0}", mask);
            (await RuleValidator.Instance.IsValidAsync(new Request(new Checks(mask)), token)).Should().Be(valid, "failure mask {0}", mask);
            ValidationResult<Request> attempt = await RuleValidator.Instance.TryValidateAsync(new Request(new Checks(mask)), token);
            attempt.TryGetValidated(out _).Should().Be(valid, "failure mask {0}", mask);
        }
    }
}
