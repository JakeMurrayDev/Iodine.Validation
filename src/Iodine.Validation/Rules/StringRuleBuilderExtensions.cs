using System.Text.RegularExpressions;

namespace Iodine.Validation;

/// <summary>
/// Provides the builder methods for the rules in <see cref="StringRules"/>.
/// </summary>
public static class StringRuleBuilderExtensions
{
    /// <summary>
    /// Adds a rule that the string must have between <paramref name="min"/> and <paramref name="max"/> characters. A <see langword="null"/> string passes.
    /// </summary>
    /// <typeparam name="T">The type of the value being validated.</typeparam>
    /// <param name="builder">The rule chain.</param>
    /// <param name="min">The minimum number of characters.</param>
    /// <param name="max">The maximum number of characters.</param>
    /// <returns>The same builder.</returns>
    [RuleStub(typeof(StringRules), nameof(StringRules.Length))]
    public static IRuleBuilder<T, string?> Length<T>(this IRuleBuilder<T, string?> builder, int min, int max) =>
        throw RuleSpecification.NotRunnable();

    /// <summary>
    /// Adds a rule that the string must have at least <paramref name="minLength"/> characters. A <see langword="null"/> string passes.
    /// </summary>
    /// <typeparam name="T">The type of the value being validated.</typeparam>
    /// <param name="builder">The rule chain.</param>
    /// <param name="minLength">The minimum number of characters.</param>
    /// <returns>The same builder.</returns>
    [RuleStub(typeof(StringRules), nameof(StringRules.MinimumLength))]
    public static IRuleBuilder<T, string?> MinimumLength<T>(this IRuleBuilder<T, string?> builder, int minLength) =>
        throw RuleSpecification.NotRunnable();

    /// <summary>
    /// Adds a rule that the string must have at most <paramref name="maxLength"/> characters. A <see langword="null"/> string passes.
    /// </summary>
    /// <typeparam name="T">The type of the value being validated.</typeparam>
    /// <param name="builder">The rule chain.</param>
    /// <param name="maxLength">The maximum number of characters.</param>
    /// <returns>The same builder.</returns>
    [RuleStub(typeof(StringRules), nameof(StringRules.MaximumLength))]
    public static IRuleBuilder<T, string?> MaximumLength<T>(this IRuleBuilder<T, string?> builder, int maxLength) =>
        throw RuleSpecification.NotRunnable();

    /// <summary>
    /// Adds a rule that the string must match a regular expression. A <see langword="null"/> string passes.
    /// </summary>
    /// <typeparam name="T">The type of the value being validated.</typeparam>
    /// <param name="builder">The rule chain.</param>
    /// <param name="regex">A static regular expression, such as a <see cref="GeneratedRegexAttribute"/> method.</param>
    /// <returns>The same builder.</returns>
    [RuleStub(typeof(StringRules), nameof(StringRules.Matches))]
    public static IRuleBuilder<T, string?> Matches<T>(this IRuleBuilder<T, string?> builder, Regex regex) =>
        throw RuleSpecification.NotRunnable();

    /// <summary>
    /// Adds a rule that the string must contain exactly one <c>@</c>, which is neither its first nor its last character. A <see langword="null"/> string passes.
    /// </summary>
    /// <typeparam name="T">The type of the value being validated.</typeparam>
    /// <param name="builder">The rule chain.</param>
    /// <returns>The same builder.</returns>
    [RuleStub(typeof(StringRules), nameof(StringRules.EmailAddress))]
    public static IRuleBuilder<T, string?> EmailAddress<T>(this IRuleBuilder<T, string?> builder) =>
        throw RuleSpecification.NotRunnable();

    /// <summary>
    /// Adds a rule that the string must be an absolute HTTP or HTTPS URL. A <see langword="null"/> string passes.
    /// </summary>
    /// <typeparam name="T">The type of the value being validated.</typeparam>
    /// <param name="builder">The rule chain.</param>
    /// <returns>The same builder.</returns>
    [RuleStub(typeof(StringRules), nameof(StringRules.Url))]
    public static IRuleBuilder<T, string?> Url<T>(this IRuleBuilder<T, string?> builder) =>
        throw RuleSpecification.NotRunnable();

    /// <summary>
    /// Adds a rule that the string must start with a prefix, using an ordinal comparison. A <see langword="null"/> string passes.
    /// </summary>
    /// <typeparam name="T">The type of the value being validated.</typeparam>
    /// <param name="builder">The rule chain.</param>
    /// <param name="prefix">The required prefix.</param>
    /// <returns>The same builder.</returns>
    [RuleStub(typeof(StringRules), nameof(StringRules.StartsWith))]
    public static IRuleBuilder<T, string?> StartsWith<T>(this IRuleBuilder<T, string?> builder, string prefix) =>
        throw RuleSpecification.NotRunnable();

    /// <summary>
    /// Adds a rule that the string must end with a suffix, using an ordinal comparison. A <see langword="null"/> string passes.
    /// </summary>
    /// <typeparam name="T">The type of the value being validated.</typeparam>
    /// <param name="builder">The rule chain.</param>
    /// <param name="suffix">The required suffix.</param>
    /// <returns>The same builder.</returns>
    [RuleStub(typeof(StringRules), nameof(StringRules.EndsWith))]
    public static IRuleBuilder<T, string?> EndsWith<T>(this IRuleBuilder<T, string?> builder, string suffix) =>
        throw RuleSpecification.NotRunnable();

    /// <summary>
    /// Adds a rule that the string must contain a substring, using an ordinal comparison. A <see langword="null"/> string passes.
    /// </summary>
    /// <typeparam name="T">The type of the value being validated.</typeparam>
    /// <param name="builder">The rule chain.</param>
    /// <param name="substring">The required substring.</param>
    /// <returns>The same builder.</returns>
    [RuleStub(typeof(StringRules), nameof(StringRules.Contains))]
    public static IRuleBuilder<T, string?> Contains<T>(this IRuleBuilder<T, string?> builder, string substring) =>
        throw RuleSpecification.NotRunnable();

    /// <summary>
    /// Adds a rule that the string must look like a phone number. A <see langword="null"/> string passes.
    /// </summary>
    /// <typeparam name="T">The type of the value being validated.</typeparam>
    /// <param name="builder">The rule chain.</param>
    /// <returns>The same builder.</returns>
    [RuleStub(typeof(StringRules), nameof(StringRules.Phone))]
    public static IRuleBuilder<T, string?> Phone<T>(this IRuleBuilder<T, string?> builder) =>
        throw RuleSpecification.NotRunnable();

    /// <summary>
    /// Adds a rule that the string must be a credit card number that passes the Luhn checksum. Spaces and hyphens are ignored. A <see langword="null"/> string passes.
    /// </summary>
    /// <typeparam name="T">The type of the value being validated.</typeparam>
    /// <param name="builder">The rule chain.</param>
    /// <returns>The same builder.</returns>
    [RuleStub(typeof(StringRules), nameof(StringRules.CreditCard))]
    public static IRuleBuilder<T, string?> CreditCard<T>(this IRuleBuilder<T, string?> builder) =>
        throw RuleSpecification.NotRunnable();

    /// <summary>
    /// Adds a rule that the string must be valid Base64 text. A <see langword="null"/> string passes.
    /// </summary>
    /// <typeparam name="T">The type of the value being validated.</typeparam>
    /// <param name="builder">The rule chain.</param>
    /// <returns>The same builder.</returns>
    [RuleStub(typeof(StringRules), nameof(StringRules.Base64String))]
    public static IRuleBuilder<T, string?> Base64String<T>(this IRuleBuilder<T, string?> builder) =>
        throw RuleSpecification.NotRunnable();
}
