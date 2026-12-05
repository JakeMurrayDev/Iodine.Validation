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

        Assert.True(result.IsValid);
        Assert.True(result.HasValue);
        Assert.Equal("valid:0", Describe(result));
        Assert.IsType<Valid>(result.Value);
        Assert.False(result.TryGetValue(out Invalid _));
    }

    [Fact]
    public void Switch_is_exhaustive_over_Valid_and_Invalid()
    {
        Assert.Equal("valid:0", Describe(new ErrorCollector().ToResult()));
        Assert.Equal("valid:1", Describe(WithWarning()));
        Assert.Equal("invalid:1", Describe(WithError()));
    }

    [Fact]
    public void Type_patterns_select_the_matching_case()
    {
        ValidationResult invalid = WithError();
        ValidationResult valid = WithWarning();

        Assert.True(invalid is Invalid);
        Assert.False(invalid is Valid);
        Assert.True(valid is Valid { Warnings.Length: 1 });
        Assert.False(valid is Invalid);
    }

    [Fact]
    public void Value_is_cached_and_never_allocates()
    {
        ValidationResult none = default;
        ValidationResult warnings = WithWarning();
        ValidationResult errors = WithError();

        Assert.Same(none.Value, none.Value);
        Assert.Same(none.Value, new ValidationResult(default(Valid)).Value);
        Assert.Same(warnings.Value, warnings.Value);
        Assert.Equal(1, ((Valid)warnings.Value!).Warnings.Length);
        Assert.Same(errors.Value, errors.Value);
        Assert.IsType<Invalid>(errors.Value);

        object? sink = null;
        AllocationAssert.NoAllocations(() =>
        {
            sink = none.Value;
            sink = warnings.Value;
            sink = errors.Value;
        });
        Assert.NotNull(sink);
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

        Assert.True(total > 0);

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
        Assert.True(fromValid.IsValid);
        Assert.True(fromValid.Errors.IsEmpty);

        Assert.True(WithError().TryGetValue(out Invalid invalid));
        ValidationResult fromInvalid = new(invalid);
        Assert.False(fromInvalid.IsValid);
        Assert.Same(invalid, fromInvalid.Value);

        Assert.True(WithWarning().TryGetValue(out Valid valid));
        ValidationResult fromWarnings = new(valid);
        Assert.True(fromWarnings.IsValid);
        Assert.Equal(1, fromWarnings.Errors.Length);
    }

    [Fact]
    public void Invalid_constructor_rejects_null()
    {
        Assert.Throws<ArgumentNullException>(() => new ValidationResult((Invalid)null!));
    }

    [Fact]
    public void TryGetValue_reports_exactly_one_case()
    {
        ValidationResult invalid = WithError();
        ValidationResult valid = WithWarning();

        Assert.False(invalid.TryGetValue(out Valid _));
        Assert.True(invalid.TryGetValue(out Invalid _));
        Assert.True(valid.TryGetValue(out Valid _));
        Assert.False(valid.TryGetValue(out Invalid _));
    }
}
