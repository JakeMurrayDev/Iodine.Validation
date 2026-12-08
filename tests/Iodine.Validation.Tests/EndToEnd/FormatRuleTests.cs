namespace Iodine.Validation.Tests.EndToEnd;

public sealed record Subscription(string? Card, string? Plan, string? Tier);

[Validator]
public sealed partial class SubscriptionValidator : Validator<Subscription>
{
    static void Rules(RuleSet<Subscription> r)
    {
        r.RuleFor(x => x.Card).NotEmpty().CreditCard();
        r.RuleFor(x => x.Plan).IsEnumName(typeof(Plan));
        r.RuleFor(x => x.Tier).IsEnumName(typeof(Plan), caseSensitive: false);
    }
}

public class FormatRuleTests
{
    [Fact]
    public void Valid_values_pass_without_allocating()
    {
        var valid = new Subscription("4111 1111 1111 1111", "Pro", "free");

        SubscriptionValidator.Instance.Validate(valid).IsValid.Should().BeTrue();
        AllocationAssert.NoAllocations(() => SubscriptionValidator.Instance.Validate(valid));
    }

    [Fact]
    public void Invalid_values_report_the_rule_codes_and_messages()
    {
        ValidationResult result = SubscriptionValidator.Instance.Validate(new Subscription("4111 1111 1111 1112", "pro", "Gold"));

        result.Errors.ToArray().Select(static e => e.Path + ":" + e.Code + ":" + e.FormatMessage()).Should().Equal(
            "Card:CreditCard:Card is not a valid credit card number.",
            "Plan:IsEnumName:Plan is not a name in the enumeration.",
            "Tier:IsEnumName:Tier is not a name in the enumeration.");
    }

    [Fact]
    public void Null_names_pass()
    {
        SubscriptionValidator.Instance.Validate(new Subscription("4111111111111111", null, null)).IsValid.Should().BeTrue();
    }
}
