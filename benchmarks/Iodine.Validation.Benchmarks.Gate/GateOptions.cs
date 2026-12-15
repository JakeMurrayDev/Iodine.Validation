namespace Iodine.Validation.Benchmarks.Gate;

/// <summary>
/// Thresholds of the regression gate.
/// </summary>
public sealed record GateOptions
{
    /// <summary>
    /// Gets the largest tolerated slowdown, relative to the baseline, of a benchmark's time over its hand-written reference.
    /// </summary>
    public double Threshold { get; init; } = 0.10;

    /// <summary>
    /// Gets the smallest slowdown, in nanoseconds per operation, that counts; smaller ones are timer and alignment noise.
    /// </summary>
    public double NoiseFloorNanoseconds { get; init; } = 0.5;

    /// <summary>
    /// Gets how many runs must each show a slowdown before it fails the gate. A slowdown seen in fewer runs is a suspect.
    /// </summary>
    public int RequiredConfirmations { get; init; } = 2;

    /// <summary>
    /// Gets a value indicating whether slowdowns are only reported, never failed or sent for a rerun (ADR 0041). New
    /// allocations and missing benchmarks still fail. For machines whose CPU differs from run to run, such as hosted CI runners.
    /// </summary>
    public bool TimingReportOnly { get; init; }

    /// <summary>
    /// Gets the method-name prefix of the gated benchmarks.
    /// </summary>
    public string SubjectPrefix { get; init; } = "Iodine";
}
