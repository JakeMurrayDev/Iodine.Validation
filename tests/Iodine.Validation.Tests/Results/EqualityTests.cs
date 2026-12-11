using Iodine.Validation.Tests.EndToEnd;

namespace Iodine.Validation.Tests.Results;

public class EqualityTests
{
    private static readonly Address Perth = new("Perth", "60000");

    private static bool s_equal;

    private static ValidationResult TwoErrors()
    {
        var collector = new ErrorCollector();
        collector.Add("Name", TestRules.NotEmpty);
        collector.Add("Email", TestRules.NotEmpty);
        return collector.ToResult();
    }

    private static ValidationResult<Address> Paired(Address value)
    {
        ValueTask<ValidationResult<Address>> pending = ((IAsyncValidator<Address>)AddressValidator.Instance).TryValidateAsync(value, TestContext.Current.CancellationToken);
        pending.IsCompletedSuccessfully.Should().BeTrue();
        return pending.Result;
    }

    [Fact]
    public void Results_without_issues_are_equal()
    {
        ValidationResult valid = AddressValidator.Instance.Validate(Perth);

        valid.Should().Be(default(ValidationResult));
        (valid == default).Should().BeTrue();
        (valid != default).Should().BeFalse();
        valid.GetHashCode().Should().Be(default(ValidationResult).GetHashCode());
    }

    [Fact]
    public void A_failing_result_equals_its_copies_but_not_a_separate_failing_validation()
    {
        ValidationResult first = TwoErrors();
        ValidationResult copy = first;
        ValidationResult second = TwoErrors();

        first.Equals(copy).Should().BeTrue();
        first.Equals((object)copy).Should().BeTrue();
        first.GetHashCode().Should().Be(copy.GetHashCode());
        (first == second).Should().BeFalse("issues are compared by reference, so a UI refreshes after each failing validation");
        first.Equals(default).Should().BeFalse();
        first.Equals("not a result").Should().BeFalse();
    }

    [Fact]
    public void Valid_outcomes_compare_their_warnings_by_reference()
    {
        var collector = new ErrorCollector();
        collector.Add("Password", TestRules.Weak);
        collector.Add("Name", TestRules.Note);
        ValidationResult warned = collector.ToResult();

        warned.TryGetValue(out Valid withWarnings).Should().BeTrue();
        warned.TryGetValue(out Valid again).Should().BeTrue();
        default(ValidationResult).TryGetValue(out Valid empty).Should().BeTrue();

        (withWarnings == again).Should().BeTrue();
        withWarnings.GetHashCode().Should().Be(again.GetHashCode());
        (withWarnings != empty).Should().BeTrue();
        empty.Should().Be(default(Valid));
        withWarnings.Equals((object)again).Should().BeTrue();
    }

    [Fact]
    public void Errors_are_equal_by_path_rule_and_attempted_value()
    {
        string path = "Lines[2].Sku";
        var error = new ValidationError(path, TestRules.NotEmpty);

        error.Should().Be(new ValidationError(string.Concat("Lines[2]", ".Sku"), TestRules.NotEmpty));
        (error == new ValidationError(path, TestRules.NotEmpty)).Should().BeTrue();
        (error != new ValidationError("Lines[2].sku", TestRules.NotEmpty)).Should().BeTrue("paths compare ordinally");
        (error != new ValidationError(path, TestRules.Create("NotEmpty"))).Should().BeTrue("descriptors compare by reference");
        (error != new ValidationError(path, TestRules.NotEmpty, 5)).Should().BeTrue();
        (new ValidationError(path, TestRules.NotEmpty, 5) == new ValidationError(path, TestRules.NotEmpty, 5)).Should().BeTrue("attempted values compare with object.Equals");
        new ValidationError(path, TestRules.NotEmpty, 5).GetHashCode().Should().Be(new ValidationError(path, TestRules.NotEmpty, 5).GetHashCode());
        default(ValidationError).Should().Be(default(ValidationError));
        default(ValidationError).GetHashCode().Should().Be(default(ValidationError).GetHashCode());
    }

    [Fact]
    public void Rule_args_are_equal_by_name_and_value()
    {
        var max = new RuleArg("MaxLength", 10);

        (max == new RuleArg("MaxLength", 10)).Should().BeTrue();
        max.GetHashCode().Should().Be(new RuleArg("MaxLength", 10).GetHashCode());
        (max != new RuleArg("MaxLength", 11)).Should().BeTrue();
        (max != new RuleArg("maxLength", 10)).Should().BeTrue();
        new RuleArg("Other", null).Equals((object)new RuleArg("Other", null)).Should().BeTrue();
    }

    [Fact]
    public void Proofs_and_paired_results_compare_their_values()
    {
        AddressValidator.Instance.TryValidate(Perth, out Validated<Address> proof, out _).Should().BeTrue();
        AddressValidator.Instance.TryValidate(Perth with { }, out Validated<Address> sameValue, out _).Should().BeTrue();
        AddressValidator.Instance.TryValidate(new Address("Hobart", "70000"), out Validated<Address> other, out _).Should().BeTrue();

        (proof == sameValue).Should().BeTrue("records are equal by value");
        proof.GetHashCode().Should().Be(sameValue.GetHashCode());
        (proof != other).Should().BeTrue();
        default(Validated<Address>).Should().Be(default(Validated<Address>));

        ValidationResult<Address> paired = Paired(Perth);
        (paired == Paired(Perth with { })).Should().BeTrue();
        paired.GetHashCode().Should().Be(Paired(Perth with { }).GetHashCode());
        (paired != Paired(new Address("Hobart", "70000"))).Should().BeTrue();
        (Paired(new Address("", "70000")) != Paired(new Address("", "70000"))).Should().BeFalse("a single failing rule reuses one cached issues instance");
    }

    [Fact]
    public void Comparing_results_through_the_default_comparer_allocates_nothing()
    {
        ValidationResult valid = AddressValidator.Instance.Validate(Perth);
        ValidationResult invalid = TwoErrors();
        ValidationResult invalidCopy = invalid;
        EqualityComparer<ValidationResult> comparer = EqualityComparer<ValidationResult>.Default;

        AllocationAssert.NoAllocations(() =>
        {
            s_equal = comparer.Equals(valid, default);
            s_equal &= comparer.Equals(invalid, invalidCopy);
            s_equal &= !comparer.Equals(valid, invalid);
        });

        s_equal.Should().BeTrue();
    }

    [Fact]
    public void Comparing_errors_valid_outcomes_and_args_through_the_default_comparer_allocates_nothing()
    {
        var error = new ValidationError("Lines[2].Sku", TestRules.NotEmpty);
        var same = new ValidationError(string.Concat("Lines[2]", ".Sku"), TestRules.NotEmpty);
        var arg = new RuleArg("MaxLength", 10);
        var sameArg = new RuleArg("MaxLength", 10);
        default(ValidationResult).TryGetValue(out Valid valid).Should().BeTrue();

        AllocationAssert.NoAllocations(() =>
        {
            s_equal = EqualityComparer<ValidationError>.Default.Equals(error, same);
            s_equal &= EqualityComparer<Valid>.Default.Equals(valid, default);
            s_equal &= EqualityComparer<RuleArg>.Default.Equals(arg, sameArg);
        });

        s_equal.Should().BeTrue();
    }

    [Fact]
    public void Comparing_proofs_and_paired_results_through_the_default_comparer_allocates_nothing()
    {
        AddressValidator.Instance.TryValidate(Perth, out Validated<Address> proof, out _).Should().BeTrue();
        AddressValidator.Instance.TryValidate(Perth with { }, out Validated<Address> sameValue, out _).Should().BeTrue();
        ValidationResult<Address> paired = Paired(Perth);
        ValidationResult<Address> pairedAgain = Paired(Perth with { });

        AllocationAssert.NoAllocations(() =>
        {
            s_equal = EqualityComparer<Validated<Address>>.Default.Equals(proof, sameValue);
            s_equal &= EqualityComparer<ValidationResult<Address>>.Default.Equals(paired, pairedAgain);
        });

        s_equal.Should().BeTrue();
    }
}
