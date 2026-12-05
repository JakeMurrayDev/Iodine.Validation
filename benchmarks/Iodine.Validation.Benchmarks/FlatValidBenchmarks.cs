using BenchmarkDotNet.Attributes;

namespace Iodine.Validation.Benchmarks;

public sealed record CreateUser(string Email, int Age);

[MemoryDiagnoser]
public class FlatValidBenchmarks
{
    private readonly CreateUser _user = new("someone@example.com", 30);

    /// <summary>
    /// Validates with a hand-written <see langword="if"/> chain, the baseline every benchmark is measured against.
    /// </summary>
    /// <returns><see langword="true"/> if the user is valid; otherwise, <see langword="false"/>.</returns>
    [Benchmark(Baseline = true)]
    public bool HandWritten()
    {
        CreateUser u = _user;
        return !string.IsNullOrEmpty(u.Email) && u.Email.Contains('@') && u.Age is >= 18 and <= 120;
    }
}
