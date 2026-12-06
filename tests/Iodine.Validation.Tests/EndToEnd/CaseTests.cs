namespace Iodine.Validation.Tests.EndToEnd;

public class CaseTests
{
    private static Checkout ValidCheckout() => new(
        "Ada",
        new Card("1234567812345678", 456),
        new Shape(new Circle(2)),
        new Dog("Rex", 3),
        [new Dog("Fido", 1), new Cat("Tom", 9)],
        new Bike(21));

    private static string[] Issues(ValidationResult result) =>
        [.. result.Errors.ToArray().Select(e => e.Path + ":" + e.Code)];

    [Fact]
    public void Valid_checkout_has_no_issues()
    {
        ValidationResult result = CheckoutValidator.Instance.Validate(ValidCheckout());

        Issues(result).Should().BeEmpty();
        CheckoutValidator.Instance.IsValid(ValidCheckout()).Should().BeTrue();
    }

    [Fact]
    public void Union_validator_runs_only_the_matching_case()
    {
        PaymentValidator validator = PaymentValidator.Instance;

        Issues(validator.Validate(new Card("1", 5))).Should().Equal(["Number:Length", "Cvv:InclusiveBetween"]);
        Issues(validator.Validate(new BankTransfer(""))).Should().Equal(["Iban:NotEmpty"]);
        Issues(validator.Validate(new Cash(-5))).Should().BeEmpty();
        validator.IsValid(new Card("1", 5)).Should().BeFalse();
        validator.IsValid(new BankTransfer("GB33BUKB20201555555555")).Should().BeTrue();
    }

    [Fact]
    public void Default_union_matches_no_case()
    {
        Issues(PaymentValidator.Instance.Validate(default)).Should().BeEmpty();
        PaymentValidator.Instance.IsValid(default).Should().BeTrue();
    }

    [Fact]
    public void Cases_add_no_path_segment()
    {
        Checkout checkout = ValidCheckout() with
        {
            Payment = new BankTransfer("x"),
            Shape = new Shape(new Square(-1)),
            Pet = new Cat("Tom", 12),
            Pets = [new Cat("", 0), new Dog("", 1)],
            Vehicle = new Bike(0),
        };

        ValidationResult result = CheckoutValidator.Instance.Validate(checkout);

        Issues(result).Should().Equal(
            [
                "Payment.Iban:Length",
                "Shape.Side:GreaterThan",
                "Pet.Lives:InclusiveBetween",
                "Pets[1].Name:NotEmpty",
                "Vehicle.Gears:GreaterThan",
            ]);
        CheckoutValidator.Instance.IsValid(checkout).Should().BeFalse();
    }

    [Fact]
    public void Null_values_skip_every_case()
    {
        Checkout checkout = ValidCheckout() with { Shape = null, Pet = null, Vehicle = null };

        Issues(CheckoutValidator.Instance.Validate(checkout)).Should().Equal(["Pet:NotNull"]);
    }

    [Fact]
    public void A_failing_case_stops_the_rest_of_the_chain()
    {
        Checkout checkout = ValidCheckout() with { Pet = new Dog("A name that is far too long", 50) };

        Issues(CheckoutValidator.Instance.Validate(checkout)).Should().Equal(["Pet.Barks:LessThan"]);
    }

    [Fact]
    public void Rules_after_the_cases_run_when_the_cases_pass()
    {
        Checkout checkout = ValidCheckout() with { Pet = new Dog("A name that is far too long", 1) };

        Issues(CheckoutValidator.Instance.Validate(checkout)).Should().Equal(["Pet:ShortName"]);
    }

    [Fact]
    public void Cases_inside_a_rule_set_run_only_for_that_set()
    {
        Checkout checkout = ValidCheckout() with { Payment = new Cash(5000) };

        Issues(CheckoutValidator.Instance.Validate(checkout)).Should().BeEmpty();
        Issues(CheckoutValidator.Instance.Validate(checkout, CheckoutValidator.Sets.Strict)).Should().Equal(["Payment.Amount:LessThan"]);
        Issues(CheckoutValidator.Instance.Validate(ValidCheckout() with { Payment = new Card("1234567812345678", 123) }, CheckoutValidator.Sets.Strict))
            .Should().Equal(["Payment.Cvv:NotEqual"]);
    }

    [Fact]
    public void The_first_matching_case_of_a_hierarchy_wins()
    {
        AnimalValidator validator = AnimalValidator.Instance;

        Issues(validator.Validate(new Puppy("Bo", 99, 60))).Should().Equal(["AgeInWeeks:LessThan"]);
        Issues(validator.Validate(new Dog("", 12))).Should().Equal(["Name:NotEmpty", "Barks:LessThan"]);
        validator.IsValid(new Dog("Rex", 12)).Should().BeFalse();
    }

    [Fact]
    public void Object_rules_and_conditions_work_inside_cases()
    {
        AnimalValidator validator = AnimalValidator.Instance;

        Issues(validator.Validate(new Dog("Rex", 7))).Should().Equal([":NotSeven"]);
        validator.IsValid(new Dog("Rex", 7)).Should().BeFalse();
        Issues(validator.Validate(new Cat("Garfield", 40))).Should().BeEmpty();
        Issues(validator.Validate(new Cat("Tom", 40))).Should().Equal(["Lives:InclusiveBetween"]);
    }

    [Fact]
    public void Validating_a_valid_checkout_does_not_allocate()
    {
        Checkout checkout = ValidCheckout();

        AllocationAssert.NoAllocations(() => CheckoutValidator.Instance.Validate(checkout, CheckoutValidator.Sets.Default | CheckoutValidator.Sets.Strict));
        AllocationAssert.NoAllocations(() => CheckoutValidator.Instance.IsValid(checkout));
    }

    [Fact]
    public void Validating_valid_unions_of_structs_does_not_allocate()
    {
        Payment cash = new Cash(5);
        Payment transfer = new BankTransfer("GB33BUKB20201555555555");
        Shape square = new Square(3);

        AllocationAssert.NoAllocations(() => PaymentValidator.Instance.Validate(cash));
        AllocationAssert.NoAllocations(() => PaymentValidator.Instance.Validate(transfer));
        AllocationAssert.NoAllocations(() => PaymentValidator.Instance.IsValid(transfer));
        AllocationAssert.NoAllocations(() => ShapeValidator.Instance.Validate(square));
        AllocationAssert.NoAllocations(() => ShapeValidator.Instance.IsValid(square));
    }
}
