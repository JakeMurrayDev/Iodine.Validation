using System.ComponentModel.DataAnnotations;

namespace Iodine.Validation.Tests.EndToEnd;

public enum Plan
{
    Free,
    Pro,
}

public sealed class Registration
{
    [Required, StringLength(20, MinimumLength = 2), Display(Name = "User name")]
    public string UserName { get; init; } = "";

    [Required, EmailAddress]
    public string? Email { get; init; }

    [Compare(nameof(Email), ErrorMessage = "{0} must match {1}.")]
    public string? ConfirmEmail { get; init; }

    [Range(18, 120)]
    public int Age { get; init; }

    [Range(0.01, double.MaxValue)]
    public decimal Deposit { get; init; }

    [Range(typeof(DateOnly), "2020-01-01", "2030-12-31")]
    public DateOnly? Start { get; init; }

    [MinLength(1), MaxLength(3)]
    public List<string> Tags { get; init; } = [];

    [RegularExpression("[A-Z]{3}", ErrorMessageResourceName = "CurrencyCode")]
    public string? Currency { get; init; }

    [Url]
    public string? Site { get; init; }

    [Phone]
    public string? Mobile { get; init; }

    [CreditCard]
    public string? Card { get; init; }

    [Base64String]
    public string? Avatar { get; init; }

    [AllowedValues("red", "green")]
    public string? Colour { get; init; }

    [DeniedValues(13)]
    public int Slot { get; init; }

    [EnumDataType(typeof(Plan))]
    public Plan Plan { get; init; }
}

public sealed record Basket(List<BasketLine>? Lines);

public sealed record BasketLine(string Sku, int Quantity);

[Validator]
public sealed partial class RegistrationValidator : Validator<Registration>
{
    static void Rules(RuleSet<Registration> r)
    {
        r.IncludeDataAnnotations();
        r.RuleFor(x => x.UserName).NotEqual("admin");
    }
}

[Validator]
public sealed partial class BasketValidator : Validator<Basket>
{
    static void Rules(RuleSet<Basket> r) => r.RuleFor(x => x.Lines).Unique(line => line.Sku);
}

public class DataAnnotationsTests
{
    private static readonly Registration s_valid = new()
    {
        UserName = "ada",
        Email = "ada@example.com",
        ConfirmEmail = "ada@example.com",
        Age = 36,
        Deposit = 10m,
        Start = new DateOnly(2026, 1, 1),
        Tags = ["a"],
        Currency = "EUR",
        Site = null,
        Mobile = "+44 20 7946 0000",
        Avatar = "aGVsbG8=",
        Colour = "red",
        Slot = 1,
        Plan = Plan.Pro,
    };

    private static readonly Basket s_validBasket = new([new BasketLine("A", 1), new BasketLine("B", 1)]);

    [Fact]
    public void Valid_model_has_no_issues_and_allocates_nothing()
    {
        RegistrationValidator.Instance.Validate(s_valid).IsValid.Should().BeTrue();
        RegistrationValidator.Instance.IsValid(s_valid).Should().BeTrue();
        BasketValidator.Instance.Validate(s_validBasket).IsValid.Should().BeTrue();

        AllocationAssert.NoAllocations(() => RegistrationValidator.Instance.Validate(s_valid));
        AllocationAssert.NoAllocations(() => RegistrationValidator.Instance.IsValid(s_valid));
        AllocationAssert.NoAllocations(() => BasketValidator.Instance.Validate(s_validBasket));
    }

    [Fact]
    public void Every_lowered_attribute_reports_its_rule()
    {
        Registration invalid = new()
        {
            UserName = "a",
            Email = "nope",
            ConfirmEmail = "other@example.com",
            Age = 17,
            Deposit = 0m,
            Start = new DateOnly(2019, 12, 31),
            Tags = ["a", "b", "c", "d"],
            Currency = "eur",
            Site = "ftp://example.com",
            Mobile = "call me",
            Card = "4111 1111 1111 1112",
            Avatar = "!",
            Colour = "blue",
            Slot = 13,
            Plan = (Plan)7,
        };

        ValidationResult result = RegistrationValidator.Instance.Validate(invalid);

        RegistrationValidator.Instance.IsValid(invalid).Should().BeFalse();
        result.Errors.ToArray().Select(e => e.Path + ":" + e.Code).Should().Equal(
            "UserName:Length",
            "Email:EmailAddress",
            "ConfirmEmail:Equal",
            "Age:InclusiveBetween",
            "Deposit:InclusiveBetween",
            "Start:InclusiveBetween",
            "Tags:MaxCount",
            "Currency:Matches",
            "Site:Url",
            "Mobile:Phone",
            "Card:CreditCard",
            "Avatar:Base64String",
            "Colour:In",
            "Slot:NotIn",
            "Plan:IsInEnum");
    }

    [Fact]
    public void Required_runs_first_and_stops_the_member_chain()
    {
        ValidationResult result = RegistrationValidator.Instance.Validate(new Registration { UserName = " ", Email = null, Tags = [] });

        result.Errors.ToArray().Select(e => e.Path + ":" + e.Code).Should().StartWith(["UserName:NotEmpty", "Email:NotEmpty"]);
        result.Errors.ToArray().Select(e => e.Path + ":" + e.Code).Should().Contain("Tags:MinCount");
    }

    [Fact]
    public void Explicit_rules_merge_after_the_lowered_ones_and_empty_strings_skip_the_pattern()
    {
        ValidationResult result = RegistrationValidator.Instance.Validate(new Registration
        {
            UserName = "admin",
            Email = "ada@example.com",
            ConfirmEmail = "ada@example.com",
            Age = 30,
            Deposit = 1m,
            Tags = ["a"],
            Currency = "",
        });

        result.Errors.ToArray().Select(e => e.Path + ":" + e.Code).Should().Equal("UserName:NotEqual");
    }

    [Fact]
    public void Display_names_messages_and_resource_keys_come_from_the_attributes()
    {
        ValidationResult result = RegistrationValidator.Instance.Validate(new Registration
        {
            UserName = "a",
            Email = "ada@example.com",
            ConfirmEmail = "x@example.com",
            Age = 30,
            Deposit = 1m,
            Tags = ["a"],
            Currency = "abc",
        });

        ValidationError[] errors = result.Errors.ToArray();
        errors[0].FormatMessage().Should().Be("User name must be between 2 and 20 characters.");
        errors[1].FormatMessage().Should().Be("ConfirmEmail must match Email.");
        errors[2].Rule.LocalizationKey.Should().Be("CurrencyCode");
    }

    [Fact]
    public void Unique_with_a_key_selector_reports_duplicate_keys()
    {
        ValidationResult result = BasketValidator.Instance.Validate(new Basket([new BasketLine("A", 1), new BasketLine("A", 2)]));

        result.Errors.ToArray().Select(e => e.Path + ":" + e.Code + ":" + e.FormatMessage()).Should().Equal(
            "Lines:Unique:Lines must not contain items with duplicate keys.");
        BasketValidator.Instance.Validate(new Basket(null)).IsValid.Should().BeTrue();
    }
}
