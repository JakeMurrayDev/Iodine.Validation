using System;
using System.Collections.Generic;
using System.Globalization;
#if NET11_0_OR_GREATER
using System.Runtime.CompilerServices;
#endif

namespace Iodine.Validation;

/// <summary>
/// Represents the outcome of a validation. A result without issues allocates nothing.
/// </summary>
/// <remarks>
/// On .NET 11 and later the result is a union of <see cref="Valid"/> and <see cref="Invalid"/>, so
/// <c>result switch { Valid v =&gt; ..., Invalid i =&gt; ... }</c> is exhaustive and doesn't box.
/// The default value is a valid result without issues.
/// </remarks>
#if NET11_0_OR_GREATER
[Union]
#endif
public readonly struct ValidationResult
#if NET11_0_OR_GREATER
    : IUnion
#endif
{
    private static readonly object s_boxedValid = new Valid(null);

    private readonly Issues? _issues;

    /// <summary>
    /// Initializes a new instance of the <see cref="ValidationResult"/> structure.
    /// </summary>
    /// <param name="valid">The valid outcome, with any warnings.</param>
    public ValidationResult(Valid valid) => _issues = valid.Issues;

    /// <summary>
    /// Initializes a new instance of the <see cref="ValidationResult"/> structure.
    /// </summary>
    /// <param name="invalid">The invalid outcome.</param>
    public ValidationResult(Invalid invalid)
    {
        ArgumentNullException.ThrowIfNull(invalid);
        _issues = invalid;
    }

    internal ValidationResult(Issues? issues) => _issues = issues;

    /// <summary>
    /// Gets a value indicating whether the validation produced no issue of <see cref="Severity.Error"/>.
    /// </summary>
    public bool IsValid => _issues is not Invalid;

    /// <summary>
    /// Gets every issue the validation produced, of every severity.
    /// </summary>
    public ReadOnlySpan<ValidationError> Errors => _issues is null ? default : _issues.All;

    /// <inheritdoc/>
    /// <remarks>
    /// The outcome as an object: a cached boxed <see cref="Valid"/> or the <see cref="Invalid"/> instance. Never allocates.
    /// </remarks>
    public object? Value => _issues switch
    {
        null => s_boxedValid,
        Invalid invalid => invalid,
        WarningIssues warnings => warnings.BoxedValid,
        _ => s_boxedValid,
    };

    /// <summary>
    /// Gets a value indicating whether the result has an outcome. Always <see langword="true"/>.
    /// </summary>
    public bool HasValue => true;

    /// <summary>
    /// Gets the valid outcome, if the validation produced no issue of <see cref="Severity.Error"/>.
    /// </summary>
    /// <param name="valid">When this method returns <see langword="true"/>, the valid outcome.</param>
    /// <returns><see langword="true"/> if the result is valid; otherwise, <see langword="false"/>.</returns>
    public bool TryGetValue(out Valid valid)
    {
        if (_issues is Invalid)
        {
            valid = default;
            return false;
        }

        valid = new Valid(_issues);
        return true;
    }

    /// <summary>
    /// Gets the invalid outcome, if the validation produced an issue of <see cref="Severity.Error"/>.
    /// </summary>
    /// <param name="invalid">When this method returns <see langword="true"/>, the invalid outcome.</param>
    /// <returns><see langword="true"/> if the result is invalid; otherwise, <see langword="false"/>.</returns>
    public bool TryGetValue(out Invalid invalid)
    {
        if (_issues is Invalid i)
        {
            invalid = i;
            return true;
        }

        invalid = null!;
        return false;
    }

    /// <summary>
    /// Formats every issue and groups the messages by path, in the shape of <c>ValidationProblemDetails.Errors</c>.
    /// </summary>
    /// <param name="formatter">The source of message templates; <see langword="null"/> to use each rule's default template.</param>
    /// <param name="culture">The culture of the messages; <see langword="null"/> for the invariant culture.</param>
    /// <returns>The messages keyed by path, with paths in the order they first appear and messages in the order they were found.</returns>
    /// <remarks>Issues of every severity are included.</remarks>
    public Dictionary<string, string[]> ToDictionary(IValidationMessageFormatter? formatter = null, CultureInfo? culture = null) =>
        ErrorShaping.ToDictionary(Errors, formatter, culture);

    /// <summary>
    /// Gets the issues at exactly <paramref name="path"/>.
    /// </summary>
    /// <param name="path">The path, such as <c>Lines[2].Sku</c>; an empty string for the root.</param>
    /// <returns>The issues at <paramref name="path"/>, of every severity, in the order they were found.</returns>
    public ValidationError[] ForPath(string path) => ErrorShaping.ForPath(Errors, path);

    /// <summary>
    /// Gets the issues at <paramref name="prefix"/> or below it.
    /// </summary>
    /// <param name="prefix">The path of the subtree, such as <c>Lines[2]</c>; an empty string for every issue.</param>
    /// <returns>
    /// The issues whose path is <paramref name="prefix"/> or continues it with <c>.</c> or <c>[</c>, of every severity, in the order they were found.
    /// </returns>
    public ValidationError[] ForPathPrefix(string prefix) => ErrorShaping.ForPathPrefix(Errors, prefix);

    /// <summary>
    /// Builds a tree of path segments from the issues.
    /// </summary>
    /// <returns>The root node, whose descendants follow the path segments, such as <c>Lines</c> → <c>[2]</c> → <c>Sku</c>.</returns>
    /// <remarks>Issues of every severity are included.</remarks>
    public ErrorNode ToTree() => ErrorNode.Build(Errors);
}
