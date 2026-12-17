namespace Iodine.Validation.Verification;

internal enum Outcome
{
    Pending,
    Pass,
    Fail,
    Fault,
    IndependentCancellation,
    RespondToCancellation,
}

internal readonly record struct Completion(int Index, Outcome Outcome);

internal sealed record ParallelModel(int Count, int Degree, bool FailFast, int WarningIndex = -1)
{
    public IEnumerable<Completion[]> Traces() => Explore(new Outcome[Count], []);

    public int Started(Outcome[] outcomes)
    {
        int firstPending = Array.IndexOf(outcomes, Outcome.Pending);
        return firstPending < 0 ? Count : Math.Min(Count, firstPending + Degree);
    }

    public bool Stopped(Outcome[] outcomes)
    {
        if (FailFast)
        {
            for (int i = 0; i < Count; i++)
            {
                switch (outcomes[i])
                {
                    case Outcome.Pending or Outcome.Fault or Outcome.IndependentCancellation:
                        return false;
                    case Outcome.Fail when i != WarningIndex:
                        return true;
                }
            }
        }

        return false;
    }

    public IEnumerable<int> Issues(Outcome[] outcomes)
    {
        for (int i = 0; i < Count; i++)
        {
            if (outcomes[i] == Outcome.Fail)
            {
                yield return i;
                if (FailFast && i != WarningIndex)
                {
                    yield break;
                }
            }
        }
    }

    private IEnumerable<Completion[]> Explore(Outcome[] outcomes, Completion[] trace)
    {
        if (trace.Length == Count)
        {
            yield return trace;
            yield break;
        }

        int started = Started(outcomes);
        Outcome last = Stopped(outcomes) ? Outcome.RespondToCancellation : Outcome.IndependentCancellation;
        for (int index = 0; index < started; index++)
        {
            if (outcomes[index] != Outcome.Pending)
            {
                continue;
            }

            for (Outcome outcome = Outcome.Pass; outcome <= last; outcome++)
            {
                outcomes[index] = outcome;
                foreach (Completion[] next in Explore(outcomes, [.. trace, new Completion(index, outcome)]))
                {
                    yield return next;
                }
            }

            outcomes[index] = Outcome.Pending;
        }
    }
}
