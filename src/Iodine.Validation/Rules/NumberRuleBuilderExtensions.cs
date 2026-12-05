namespace Iodine.Validation;

/// <summary>
/// Provides the builder methods for the rules in <see cref="NumberRules"/>.
/// </summary>
public static class NumberRuleBuilderExtensions
{
    /// <summary>
    /// Adds a rule that the number must have at most <paramref name="precision"/> digits, of which at most <paramref name="scale"/> follow the decimal point.
    /// </summary>
    /// <typeparam name="T">The type of the value being validated.</typeparam>
    /// <param name="builder">The rule chain.</param>
    /// <param name="precision">The maximum number of significant digits.</param>
    /// <param name="scale">The maximum number of digits after the decimal point.</param>
    /// <param name="ignoreTrailingZeros"><see langword="true"/> to ignore zeros at the end of the fractional part, such as in <c>1.50</c>; otherwise, <see langword="false"/>.</param>
    /// <returns>The same builder.</returns>
    [RuleStub(typeof(NumberRules), nameof(NumberRules.PrecisionScale))]
    public static IRuleBuilder<T, decimal> PrecisionScale<T>(this IRuleBuilder<T, decimal> builder, int precision, int scale, bool ignoreTrailingZeros) =>
        throw RuleSpecification.NotRunnable();

    /// <summary>
    /// Adds a rule that the nullable number must have at most <paramref name="precision"/> digits, of which at most <paramref name="scale"/> follow the decimal point. A <see langword="null"/> value passes.
    /// </summary>
    /// <typeparam name="T">The type of the value being validated.</typeparam>
    /// <param name="builder">The rule chain.</param>
    /// <param name="precision">The maximum number of significant digits.</param>
    /// <param name="scale">The maximum number of digits after the decimal point.</param>
    /// <param name="ignoreTrailingZeros"><see langword="true"/> to ignore zeros at the end of the fractional part, such as in <c>1.50</c>; otherwise, <see langword="false"/>.</param>
    /// <returns>The same builder.</returns>
    [RuleStub(typeof(NumberRules), nameof(NumberRules.PrecisionScale))]
    public static IRuleBuilder<T, decimal?> PrecisionScale<T>(this IRuleBuilder<T, decimal?> builder, int precision, int scale, bool ignoreTrailingZeros) =>
        throw RuleSpecification.NotRunnable();
}
