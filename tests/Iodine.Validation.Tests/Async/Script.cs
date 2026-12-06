namespace Iodine.Validation.Tests.Async;

internal enum ScriptMode
{
    Synchronous,
    Delayed,
    Manual,
}

internal sealed class ScriptContext
{
    private readonly object _gate = new();
    private readonly Dictionary<string, TaskCompletionSource<bool>> _manual = new(StringComparer.Ordinal);

    public ScriptContext(ScriptMode mode) => Mode = mode;

    public ScriptMode Mode { get; }

    public List<string> Calls { get; } = [];

    public List<string> Tokens { get; } = [];

    public int Pending { get; private set; }

    public int MaxPending { get; private set; }

    public Dictionary<string, bool> Overrides { get; } = new(StringComparer.Ordinal);

    public string[] CallsSnapshot()
    {
        lock (_gate)
        {
            return [.. Calls];
        }
    }

    public TaskCompletionSource<bool> Manual(string name)
    {
        lock (_gate)
        {
            return _manual[name];
        }
    }

    public ValueTask<bool> Run(string name, bool result, CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            Calls.Add(name);
            if (cancellationToken.CanBeCanceled)
            {
                Tokens.Add(name);
            }

            if (Overrides.TryGetValue(name, out bool forced))
            {
                result = forced;
            }
        }

        return Mode switch
        {
            ScriptMode.Synchronous => new ValueTask<bool>(result),
            ScriptMode.Delayed => DelayThen(result, cancellationToken),
            _ => Wait(name, cancellationToken),
        };
    }

    private async ValueTask<bool> DelayThen(bool result, CancellationToken cancellationToken)
    {
        Enter();
        try
        {
            await Task.Delay(5, cancellationToken);
            return result;
        }
        finally
        {
            Exit();
        }
    }

    private async ValueTask<bool> Wait(string name, CancellationToken cancellationToken)
    {
        var source = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        lock (_gate)
        {
            _manual[name] = source;
        }

        Enter();
        try
        {
            return await source.Task.WaitAsync(cancellationToken);
        }
        finally
        {
            Exit();
        }
    }

    private void Enter()
    {
        lock (_gate)
        {
            Pending++;
            MaxPending = Math.Max(MaxPending, Pending);
        }
    }

    private void Exit()
    {
        lock (_gate)
        {
            Pending--;
        }
    }
}

internal static class Script
{
    private static readonly AsyncLocal<ScriptContext?> s_current = new();

    public static ScriptContext Begin(ScriptMode mode = ScriptMode.Synchronous)
    {
        var context = new ScriptContext(mode);
        s_current.Value = context;
        return context;
    }

    public static void Clear() => s_current.Value = null;

    public static ValueTask<bool> Check(string name, string? detail, bool result, CancellationToken cancellationToken) =>
        s_current.Value is { } context ? context.Run(name + ":" + detail, result, cancellationToken) : new ValueTask<bool>(result);

    public static ValueTask<bool> Check(string name, bool result, CancellationToken cancellationToken) =>
        s_current.Value is { } context ? context.Run(name, result, cancellationToken) : new ValueTask<bool>(result);
}
