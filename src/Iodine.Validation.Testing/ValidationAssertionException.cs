using System;

namespace Iodine.Validation.Testing;

/// <summary>
/// The exception that is thrown when a validation assertion fails.
/// </summary>
/// <remarks>
/// Every test framework reports an unhandled exception as a failure, so the assertions need no framework-specific integration.
/// </remarks>
public sealed class ValidationAssertionException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ValidationAssertionException"/> class.
    /// </summary>
    public ValidationAssertionException()
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ValidationAssertionException"/> class.
    /// </summary>
    /// <param name="message">The message that describes the failed assertion.</param>
    public ValidationAssertionException(string message)
        : base(message)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ValidationAssertionException"/> class.
    /// </summary>
    /// <param name="message">The message that describes the failed assertion.</param>
    /// <param name="innerException">The exception that is the cause of the current exception, or <see langword="null"/>.</param>
    public ValidationAssertionException(string message, Exception? innerException)
        : base(message, innerException)
    {
    }
}
