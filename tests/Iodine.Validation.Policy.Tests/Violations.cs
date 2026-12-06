namespace Iodine.Validation.Policy.Tests;

/// <summary>
/// Collects policy violations and reports them all at once.
/// </summary>
internal sealed class Violations
{
    private readonly List<string> _items = [];

    /// <summary>
    /// Records a violation.
    /// </summary>
    /// <param name="location">Where the violation is, such as <c>src/X.cs:12</c>.</param>
    /// <param name="message">What is wrong and what to do instead.</param>
    public void Add(string location, string message) => _items.Add(location + ": " + message);

    /// <summary>
    /// Fails the test if any violation was recorded.
    /// </summary>
    /// <param name="policy">The policy and the ADR that defines it.</param>
    public void AssertNone(string policy)
    {
        if (_items.Count > 0)
        {
            throw new Xunit.Sdk.XunitException(policy + " — " + _items.Count + " violation(s):\n  " + string.Join("\n  ", _items.Order(StringComparer.Ordinal)));
        }
    }
}
