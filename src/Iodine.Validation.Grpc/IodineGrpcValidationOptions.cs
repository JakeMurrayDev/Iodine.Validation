using System.Globalization;

namespace Iodine.Validation.Grpc;

/// <summary>
/// Configures how the gRPC server interceptor validates requests and reports invalid ones.
/// </summary>
public sealed class IodineGrpcValidationOptions
{
    /// <summary>
    /// Gets or sets a value indicating whether every request message must have a registered validator.
    /// </summary>
    /// <remarks>
    /// When <see langword="false"/>, the default, a request whose type has no registered <see cref="IAsyncValidator{T}"/>
    /// reaches the service unvalidated, so messages such as <c>google.protobuf.Empty</c> need no validator. When
    /// <see langword="true"/>, such a call fails with <c>Internal</c>, so a forgotten registration can't pass silently.
    /// </remarks>
    public bool RequireValidator { get; set; }

    /// <summary>
    /// Gets or sets the status message of rejected calls; <see langword="null"/> for <see cref="ValidationResultGrpcExtensions.DefaultMessage"/>.
    /// </summary>
    public string? Message { get; set; }

    /// <summary>
    /// Gets or sets the culture of the violation messages; <see langword="null"/> for <see cref="CultureInfo.CurrentUICulture"/> of the call.
    /// </summary>
    public CultureInfo? Culture { get; set; }
}
