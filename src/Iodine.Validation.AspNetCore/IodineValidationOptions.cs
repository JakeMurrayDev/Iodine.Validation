using System.Globalization;

namespace Iodine.Validation.AspNetCore;

/// <summary>
/// Configures how Iodine.Validation results are reported over HTTP.
/// </summary>
/// <remarks>
/// Messages are formatted with the <see cref="IValidationMessageFormatter"/> registered in the service provider, if any,
/// so localized templates apply to every response.
/// </remarks>
public sealed class IodineValidationOptions
{
    /// <summary>
    /// Gets or sets the status code of the problem returned by the <c>Validate&lt;T&gt;()</c> endpoint filter.
    /// </summary>
    /// <value>The default is <c>400</c>. Use <c>422</c> for Unprocessable Content.</value>
    public int StatusCode { get; set; } = 400;

    /// <summary>
    /// Gets or sets a value indicating whether problems returned by the <c>Validate&lt;T&gt;()</c> endpoint filter include warnings and information.
    /// </summary>
    /// <value>
    /// The default is <see langword="false"/>. When <see langword="true"/>, non-error issues are added to the problem's
    /// <c>warnings</c> and <c>info</c> extensions, keyed by path like <c>errors</c>.
    /// </value>
    public bool IncludeWarnings { get; set; }

    /// <summary>
    /// Gets or sets the culture used to look up message templates and format argument values.
    /// </summary>
    /// <value>The default is <see langword="null"/>, which uses <see cref="CultureInfo.CurrentUICulture"/> of the request.</value>
    public CultureInfo? Culture { get; set; }
}
