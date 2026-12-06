namespace Iodine.Validation.Benchmarks.Gate;

/// <summary>
/// Thrown when the gate's inputs are unusable, such as a missing or malformed report.
/// </summary>
public sealed class GateException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="GateException"/> class.
    /// </summary>
    public GateException()
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="GateException"/> class with a message.
    /// </summary>
    /// <param name="message">The message.</param>
    public GateException(string message)
        : base(message)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="GateException"/> class with a message and inner exception.
    /// </summary>
    /// <param name="message">The message.</param>
    /// <param name="innerException">The cause.</param>
    public GateException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
