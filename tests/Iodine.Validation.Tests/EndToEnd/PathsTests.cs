namespace Iodine.Validation.Tests.EndToEnd;

public sealed class Field<T>(T value)
{
    public T Value { get; } = value;
}

public sealed record SignUpForm(Field<string> Email, Field<string> DisplayName, List<OrderLine> Lines);

[Validator(PathNaming = PathNaming.CamelCase)]
public sealed partial class SignUpFormValidator : Validator<SignUpForm>
{
    static void Rules(RuleSet<SignUpForm> r)
    {
        r.RuleFor(x => x.Email.Value).NotEmpty().EmailAddress().WithPath("Email");
        r.RuleFor(x => x.DisplayName.Value).NotEmpty().WithPath("profile.displayName").WithName("Shown name");
        r.RuleForEach(x => x.Lines).SetValidator<OrderLineValidator>();
    }
}

public class PathsTests
{
    private static readonly SignUpForm Bad = new(new Field<string>(""), new Field<string>(""), [new OrderLine("ABCD", 1), new OrderLine("", 0)]);

    private static readonly SignUpForm Good = new(new Field<string>("a@b.c"), new Field<string>("Ann"), [new OrderLine("ABCD", 1)]);

    [Fact]
    public void WithPath_reports_wrapped_values_at_the_given_path()
    {
        ValidationResult result = SignUpFormValidator.Instance.Validate(Bad);

        result.Errors.ToArray().Select(e => e.Path + ":" + e.Code).Should().Equal(
            "Email:NotEmpty",
            "profile.displayName:NotEmpty",
            "lines[1].Sku:NotEmpty",
            "lines[1].Quantity:GreaterThan");
        result.TryGetFirst("Email", out ValidationError email).Should().BeTrue();
        email.FormatMessage().Should().Be("Email must not be empty.");
        result.TryGetFirst("profile.displayName", out ValidationError shown).Should().BeTrue();
        shown.FormatMessage().Should().Be("Shown name must not be empty.");
        shown.Rule.PropertyName.Should().Be("DisplayName.Value");
    }

    [Fact]
    public void Paths_constants_find_the_reported_issues()
    {
        ValidationResult result = SignUpFormValidator.Instance.Validate(Bad);

        SignUpFormValidator.Paths.Email.Should().Be("Email");
        SignUpFormValidator.Paths.Profile_DisplayName.Should().Be("profile.displayName");
        SignUpFormValidator.Paths.Lines.Should().Be("lines");
        result.HasErrors(SignUpFormValidator.Paths.Email).Should().BeTrue();
        result.HasErrors(SignUpFormValidator.Paths.Profile_DisplayName).Should().BeTrue();
        result.HasErrors(SignUpFormValidator.Paths.LinesAt(0, OrderLineValidator.Paths.Sku)).Should().BeFalse();

        string sku = SignUpFormValidator.Paths.LinesAt(1, OrderLineValidator.Paths.Sku);
        sku.Should().Be("lines[1].Sku");
        int count = 0;
        foreach (ref readonly ValidationError error in result.ErrorsFor(sku))
        {
            error.Path.Should().Be(sku);
            count++;
        }

        count.Should().Be(1);
        result.HasErrors(SignUpFormValidator.Paths.LinesAt(1, OrderLineValidator.Paths.Quantity)).Should().BeTrue();
    }

    [Fact]
    public void Looking_up_by_a_Paths_constant_allocates_nothing()
    {
        ValidationResult result = SignUpFormValidator.Instance.Validate(Bad);
        SignUpFormValidator.Instance.Validate(Good).IsValid.Should().BeTrue();

        AllocationAssert.NoAllocations(() => result.TryGetFirst(SignUpFormValidator.Paths.Email, out _));
        AllocationAssert.NoAllocations(() => result.HasErrors(SignUpFormValidator.Paths.Profile_DisplayName));
        AllocationAssert.NoAllocations(() => SignUpFormValidator.Instance.Validate(Good));
    }
}
