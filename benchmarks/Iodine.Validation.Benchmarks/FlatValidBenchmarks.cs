using BenchmarkDotNet.Attributes;

namespace Iodine.Validation.Benchmarks;

public sealed record CreateUser(string Email, int Age);

[MemoryDiagnoser]
public class FlatValidBenchmarks
{
    private readonly CreateUser _user = new("someone@example.com", 30);

    /// <summary>The baseline every Iodine benchmark is measured against (target: within 1.2×).</summary>
    [Benchmark(Baseline = true)]
    public bool HandWritten()
    {
        CreateUser u = _user;
        return !string.IsNullOrEmpty(u.Email) && u.Email.Contains('@') && u.Age is >= 18 and <= 120;
    }

    // Iodine, FluentValidation, ZeroAlloc.Validation and M.E.V benchmarks are added as features land.
}
