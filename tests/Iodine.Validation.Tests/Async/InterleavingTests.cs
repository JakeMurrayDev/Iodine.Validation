namespace Iodine.Validation.Tests.Async;

public class InterleavingTests
{
    private static readonly string[] BlockRules = ["EmailIsFree", "VatIsValid", "PostCodeExists"];

    private static readonly string[] BlockPaths = ["Email", "Vat", "Location.PostCode"];

    private static readonly string[] FailFastRules = ["EmailIsFree", "VatIsValid"];

    private static Signup Signup() => new("ada@example.com", "Ada", "GB1", new Location("Leeds", "6AB"), [], 30);

    [Fact]
    public async Task Parallel_block_reports_the_same_errors_for_every_completion_order_and_outcome()
    {
        int cases = 0;
        foreach (int[] order in Permutations(BlockRules.Length))
        {
            for (int outcomes = 0; outcomes < 1 << BlockRules.Length; outcomes++)
            {
                ScriptContext script = Script.Begin(ScriptMode.Manual);
                ValueTask<ValidationResult> pending = ParallelSignupValidator.Instance.ValidateAsync(Signup(), cancellationToken: TestContext.Current.CancellationToken);
                script.CallsSnapshot().Should().Equal(BlockRules);

                foreach (int rule in order)
                {
                    script.Manual(BlockRules[rule]).SetResult(Passes(outcomes, rule));
                }

                ValidationResult result = await pending;

                Paths(result).Should().Equal(Expected(BlockPaths, outcomes), "order {0} and outcomes {1} must not change the errors", string.Join(",", order), outcomes);
                cases++;
            }
        }

        cases.Should().Be(48);
    }

    [Fact]
    public async Task Parallel_block_rethrows_the_first_exception_in_declaration_order_after_every_rule_finishes()
    {
        foreach (int[] order in Permutations(BlockRules.Length))
        {
            for (int faults = 1; faults < 1 << BlockRules.Length; faults++)
            {
                ScriptContext script = Script.Begin(ScriptMode.Manual);
                ValueTask<ValidationResult> pending = ParallelSignupValidator.Instance.ValidateAsync(Signup(), cancellationToken: TestContext.Current.CancellationToken);

                foreach (int rule in order)
                {
                    if (Passes(faults, rule))
                    {
                        script.Manual(BlockRules[rule]).SetException(new InvalidOperationException(BlockRules[rule]));
                    }
                    else
                    {
                        script.Manual(BlockRules[rule]).SetResult(true);
                    }
                }

                Func<Task> act = async () => await pending;
                await act.Should().ThrowAsync<InvalidOperationException>().WithMessage(BlockRules[FirstSet(faults)]);
                script.Pending.Should().Be(0);
            }
        }
    }

    [Fact]
    public async Task StopOnFirstFailure_reports_the_first_failure_in_declaration_order_for_every_interleaving()
    {
        foreach (int[] order in Permutations(FailFastRules.Length))
        {
            for (int outcomes = 0; outcomes < 1 << FailFastRules.Length; outcomes++)
            {
                ScriptContext script = Script.Begin(ScriptMode.Manual);
                ValueTask<ValidationResult> pending = FailFastSignupValidator.Instance.ValidateAsync(Signup(), cancellationToken: TestContext.Current.CancellationToken);
                script.CallsSnapshot().Should().Equal(FailFastRules);

                foreach (int rule in order)
                {
                    script.Manual(FailFastRules[rule]).TrySetResult(Passes(outcomes, rule));
                }

                ValidationResult result = await pending;

                string[] all = Expected(["Email", "Vat"], outcomes);
                Paths(result).Should().Equal(all.Length == 0 ? all : [all[0]], "order {0} and outcomes {1}", string.Join(",", order), outcomes);
            }
        }
    }

    private static bool Passes(int bits, int rule) => (bits & (1 << rule)) != 0;

    private static int FirstSet(int bits)
    {
        int rule = 0;
        while (!Passes(bits, rule))
        {
            rule++;
        }

        return rule;
    }

    private static string[] Expected(string[] paths, int outcomes)
    {
        var expected = new List<string>();
        for (int rule = 0; rule < paths.Length; rule++)
        {
            if (!Passes(outcomes, rule))
            {
                expected.Add(paths[rule]);
            }
        }

        return [.. expected];
    }

    private static string[] Paths(ValidationResult result)
    {
        var paths = new string[result.Errors.Length];
        for (int i = 0; i < paths.Length; i++)
        {
            paths[i] = result.Errors[i].Path;
        }

        return paths;
    }

    private static List<int[]> Permutations(int count)
    {
        var all = new List<int[]>();
        Permute([.. Enumerable.Range(0, count)], 0, all);
        return all;
    }

    private static void Permute(int[] items, int start, List<int[]> all)
    {
        if (start == items.Length)
        {
            all.Add([.. items]);
            return;
        }

        for (int i = start; i < items.Length; i++)
        {
            (items[start], items[i]) = (items[i], items[start]);
            Permute(items, start + 1, all);
            (items[start], items[i]) = (items[i], items[start]);
        }
    }
}
