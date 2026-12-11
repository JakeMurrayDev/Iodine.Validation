namespace Iodine.Validation.Tests.Rules;

internal sealed record Order(DateOnly Start, DateOnly End, int? MinQuantity, int MaxQuantity, string? Password);

internal static class StubBinding
{
    public static IRuleBuilder<Order, TProperty> Chain<TProperty>() => new FakeRuleBuilder<TProperty>();

    public static Type BoundType<TResult>(Func<TResult> call)
    {
        FluentActions.Invoking(() => call()).Should().ThrowExactly<NotSupportedException>();
        return typeof(TResult);
    }

    private sealed class FakeRuleBuilder<TProperty> : IRuleBuilder<Order, TProperty>
    {
        public IRuleBuilder<Order, TProperty> When(Func<Order, bool> condition) => this;

        public IRuleBuilder<Order, TProperty> Unless(Func<Order, bool> condition) => this;

        public IRuleBuilder<Order, TProperty> Must(Func<TProperty, bool> predicate) => this;

        public IRuleBuilder<Order, TProperty> Must(Func<Order, TProperty, bool> predicate) => this;

        public IRuleBuilder<Order, TProperty> SetValidator<TValidator>()
            where TValidator : class => this;

        public IRuleBuilder<Order, TProperty> WithMessage(string message) => this;

        public IRuleBuilder<Order, TProperty> WithCode(string code) => this;

        public IRuleBuilder<Order, TProperty> WithSeverity(Severity severity) => this;

        public IRuleBuilder<Order, TProperty> WithName(string displayName) => this;

        public IRuleBuilder<Order, TProperty> WithPath(string path) => this;

        public IRuleBuilder<Order, TProperty> Cascade(Cascade mode) => this;

        public IRuleBuilder<Order, TProperty> IncludeValue() => this;

        public IRuleBuilder<Order, TProperty> Case<TCase>(Action<RuleSet<TCase>> rules) => this;

        public IRuleBuilder<Order, TProperty> MustAsync(Func<TProperty, CancellationToken, ValueTask<bool>> predicate) => this;

        public IRuleBuilder<Order, TProperty> MustAsync(Func<Order, TProperty, CancellationToken, ValueTask<bool>> predicate) => this;

        public IRuleBuilder<Order, TProperty> EvenIfInvalid() => this;

        public IRuleBuilder<Order, TProperty> InParallel(int maxDegree) => this;
    }
}
