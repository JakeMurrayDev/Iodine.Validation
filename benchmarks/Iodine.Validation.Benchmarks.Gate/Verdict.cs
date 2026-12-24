namespace Iodine.Validation.Benchmarks.Gate;

/// <summary>
/// The gate's verdict on one benchmark.
/// </summary>
public enum Verdict
{
    /// <summary>
    /// Within the thresholds.
    /// </summary>
    Pass,

    /// <summary>
    /// Faster or allocating less than the baseline by more than the threshold; the baseline can be refreshed.
    /// </summary>
    Improved,

    /// <summary>
    /// Slower in some runs but not in all of them, so treated as noise.
    /// </summary>
    NotReproduced,

    /// <summary>
    /// Slower in every run, but timing is report-only (<see cref="GateOptions.TimingReportOnly"/>), so it doesn't fail.
    /// </summary>
    Slower,

    /// <summary>
    /// Slower in every run so far, but in fewer runs than <see cref="GateOptions.RequiredConfirmations"/>; rerun it to confirm.
    /// </summary>
    Suspect,

    /// <summary>
    /// A new allocation, or a slowdown confirmed by the required number of runs. Fails the gate.
    /// </summary>
    Regression,

    /// <summary>
    /// In the baseline but in none of the runs. Fails the gate until the baseline is updated.
    /// </summary>
    Missing,

    /// <summary>
    /// Gated in the runs but not in the baseline. Reported, not failed.
    /// </summary>
    New,
}
