namespace Iodine.Validation.Tests.Results;

public class ValidationResultUnionTests
{
    private static ValidationResult WithError()
    {
        var collector = new ErrorCollector();
        collector.Add("Name", TestRules.NotEmpty);
        return collector.ToResult();
    }

    private static ValidationResult WithWarning()
    {
        var collector = new ErrorCollector();
        collector.Add("Password", TestRules.Weak);
        return collector.ToResult();
    }

    private static string Describe(ValidationResult result) => result switch
    {
        Valid v => "valid:" + v.Warnings.Length,
        Invalid i => "invalid:" + i.Errors.Length,
    };

    [Fact]
    public void Default_result_is_Valid_without_warnings()
    {
        ValidationResult result = default;

        result.IsValid.Should().BeTrue();
        result.HasValue.Should().BeTrue();
        Describe(result).Should().Be("valid:0");
        result.Value.Should().BeOfType<Valid>();
        result.TryGetValue(out Invalid _).Should().BeFalse();
    }

    [Fact]
    public void Switch_is_exhaustive_over_Valid_and_Invalid()
    {
        Describe(new ErrorCollector().ToResult()).Should().Be("valid:0");
        Describe(WithWarning()).Should().Be("valid:1");
        Describe(WithError()).Should().Be("invalid:1");
    }

    [Fact]
    public void Type_patterns_select_the_matching_case()
    {
        ValidationResult invalid = WithError();
        ValidationResult valid = WithWarning();

        (invalid is Invalid).Should().BeTrue();
        (invalid is Valid).Should().BeFalse();
        (valid is Valid { Warnings.Length: 1 }).Should().BeTrue();
        (valid is Invalid).Should().BeFalse();
    }

    [Fact]
    public void Value_is_cached_and_never_allocates()
    {
        ValidationResult none = default;
        ValidationResult warnings = WithWarning();
        ValidationResult errors = WithError();

        none.Value.Should().BeSameAs(none.Value);
        (new ValidationResult(default(Valid)).Value).Should().BeSameAs(none.Value);
        warnings.Value.Should().BeSameAs(warnings.Value);
        ((Valid)warnings.Value!).Warnings.Length.Should().Be(1);
        errors.Value.Should().BeSameAs(errors.Value);
        errors.Value.Should().BeOfType<Invalid>();

        object? sink = null;
        AllocationAssert.NoAllocations(() =>
        {
            sink = none.Value;
            sink = warnings.Value;
            sink = errors.Value;
        });
        sink.Should().NotBeNull();
    }

    [Fact]
    public void Pattern_matching_does_not_allocate()
    {
        ValidationResult none = default;
        ValidationResult warnings = WithWarning();
        ValidationResult errors = WithError();
        int total = 0;

        AllocationAssert.NoAllocations(() =>
        {
            total += Count(none) + Count(warnings) + Count(errors);
        });

        (total > 0).Should().BeTrue();

        static int Count(ValidationResult result) => result switch
        {
            Valid v => v.Warnings.Length,
            Invalid i => i.Errors.Length,
        };
    }

    [Fact]
    public void Constructors_wrap_each_case()
    {
        ValidationResult fromValid = new(default(Valid));
        fromValid.IsValid.Should().BeTrue();
        fromValid.Errors.IsEmpty.Should().BeTrue();

        WithError().TryGetValue(out Invalid invalid).Should().BeTrue();
        ValidationResult fromInvalid = new(invalid);
        fromInvalid.IsValid.Should().BeFalse();
        fromInvalid.Value.Should().BeSameAs(invalid);

        WithWarning().TryGetValue(out Valid valid).Should().BeTrue();
        ValidationResult fromWarnings = new(valid);
        fromWarnings.IsValid.Should().BeTrue();
        fromWarnings.Errors.Length.Should().Be(1);
    }

    [Fact]
    public void Invalid_constructor_rejects_null()
    {
        FluentActions.Invoking(() => new ValidationResult((Invalid)null!)).Should().ThrowExactly<ArgumentNullException>();
    }

    [Fact]
    public void TryGetValue_reports_exactly_one_case()
    {
        ValidationResult invalid = WithError();
        ValidationResult valid = WithWarning();

        invalid.TryGetValue(out Valid _).Should().BeFalse();
        invalid.TryGetValue(out Invalid _).Should().BeTrue();
        valid.TryGetValue(out Valid _).Should().BeTrue();
        valid.TryGetValue(out Invalid _).Should().BeFalse();
    }
}
