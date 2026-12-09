namespace Iodine.Validation.Tests.Results;

public class ErrorCollectorTests
{
    [Fact]
    public void Empty_collector_has_no_issues_and_produces_the_default_result()
    {
        var collector = new ErrorCollector();

        ValidationResult result = collector.ToResult();

        collector.Count.Should().Be(0);
        collector.ErrorCount.Should().Be(0);
        result.IsValid.Should().BeTrue();
        result.Errors.IsEmpty.Should().BeTrue();
    }

    [Fact]
    public void Grows_past_its_initial_capacity_and_keeps_insertion_order()
    {
        var collector = new ErrorCollector();
        for (int i = 0; i < 37; i++)
        {
            collector.Add("P" + i, TestRules.NotEmpty);
        }

        ReadOnlySpan<ValidationError> errors = collector.ToResult().Errors;

        collector.Count.Should().Be(37);
        errors.Length.Should().Be(37);
        for (int i = 0; i < errors.Length; i++)
        {
            errors[i].Path.Should().Be("P" + i);
        }
    }

    [Fact]
    public void ErrorCount_counts_only_errors_while_Count_counts_every_severity()
    {
        var collector = new ErrorCollector();

        collector.Add("A", TestRules.Weak);
        collector.Add("B", TestRules.NotEmpty);
        collector.Add("C", TestRules.Note);
        collector.Add("D", TestRules.NotEmpty);

        collector.Count.Should().Be(4);
        collector.ErrorCount.Should().Be(2);
    }

    [Fact]
    public void Add_keeps_the_attempted_value()
    {
        var collector = new ErrorCollector();

        collector.Add("Age", TestRules.NotEmpty, 42);

        ValidationError error = collector.ToResult().Errors[0];
        error.AttemptedValue.Should().Be(42);
        error.Rule.Should().BeSameAs(TestRules.NotEmpty);
        error.Severity.Should().Be(Severity.Error);
        error.Code.Should().Be("NotEmpty");
    }

    [Fact]
    public void PrefixPaths_with_a_segment_prefixes_only_issues_added_since_start()
    {
        var collector = new ErrorCollector();
        collector.Add("Name", TestRules.NotEmpty);
        int start = collector.Count;
        collector.Add("City", TestRules.NotEmpty, "x");
        collector.Add(string.Empty, TestRules.Weak);
        collector.Add("[3]", TestRules.NotEmpty);
        collector.Add("Lines[1].Sku", TestRules.NotEmpty);

        collector.PrefixPaths(start, "Address");

        ReadOnlySpan<ValidationError> errors = collector.ToResult().Errors;
        errors[0].Path.Should().Be("Name");
        errors[1].Path.Should().Be("Address.City");
        errors[1].AttemptedValue.Should().Be("x");
        errors[2].Path.Should().Be("Address");
        errors[2].Rule.Should().BeSameAs(TestRules.Weak);
        errors[3].Path.Should().Be("Address[3]");
        errors[4].Path.Should().Be("Address.Lines[1].Sku");
    }

    [Fact]
    public void PrefixPaths_with_an_index_prefixes_an_element_segment()
    {
        var collector = new ErrorCollector();
        collector.Add("Name", TestRules.NotEmpty);
        int start = collector.Count;
        collector.Add("Sku", TestRules.NotEmpty, 7);
        collector.Add(string.Empty, TestRules.NotEmpty);
        collector.Add("[0]", TestRules.Note);
        collector.Add("Tags[1]", TestRules.NotEmpty);

        collector.PrefixPaths(start, "Lines", 12);

        ReadOnlySpan<ValidationError> errors = collector.ToResult().Errors;
        errors[0].Path.Should().Be("Name");
        errors[1].Path.Should().Be("Lines[12].Sku");
        errors[1].AttemptedValue.Should().Be(7);
        errors[2].Path.Should().Be("Lines[12]");
        errors[3].Path.Should().Be("Lines[12][0]");
        errors[4].Path.Should().Be("Lines[12].Tags[1]");
    }

    [Fact]
    public void PrefixPaths_of_a_root_collection_starts_with_the_index()
    {
        var collector = new ErrorCollector();
        collector.Add("Sku", TestRules.NotEmpty);

        collector.PrefixPaths(0, string.Empty, 4);

        collector.ToResult().Errors[0].Path.Should().Be("[4].Sku");
    }

    [Fact]
    public void Nested_prefixes_compose_from_the_inside_out()
    {
        var collector = new ErrorCollector();
        collector.Add("Sku", TestRules.NotEmpty);
        collector.PrefixPaths(0, "Lines", 2);
        collector.PrefixPaths(0, "Order");

        collector.ToResult().Errors[0].Path.Should().Be("Order.Lines[2].Sku");
    }

    [Fact]
    public void PrefixPaths_is_a_no_op_when_nothing_was_added()
    {
        var collector = new ErrorCollector();

        collector.PrefixPaths(0, "Address");
        collector.PrefixPaths(0, "Lines", 1);

        collector.Count.Should().Be(0);
        collector.ToResult().Errors.IsEmpty.Should().BeTrue();
    }

    [Fact]
    public void ToResult_with_an_error_is_Invalid_with_every_issue()
    {
        var collector = new ErrorCollector();
        collector.Add("A", TestRules.Weak);
        collector.Add("B", TestRules.NotEmpty);

        ValidationResult result = collector.ToResult();

        result.IsValid.Should().BeFalse();
        result.TryGetValue(out Invalid invalid).Should().BeTrue();
        invalid.Errors.Length.Should().Be(2);
        result.Errors.Length.Should().Be(2);
        result.Value.Should().BeSameAs(invalid);
    }

    [Fact]
    public void ToResult_with_only_warnings_and_info_is_Valid_with_warnings()
    {
        var collector = new ErrorCollector();
        collector.Add("A", TestRules.Weak);
        collector.Add("B", TestRules.Note);

        ValidationResult result = collector.ToResult();

        result.IsValid.Should().BeTrue();
        result.TryGetValue(out Valid valid).Should().BeTrue();
        valid.Warnings.Length.Should().Be(2);
        valid.Warnings[0].Path.Should().Be("A");
        result.Errors.Length.Should().Be(2);
        result.Value.Should().BeOfType<Valid>();
    }

    [Fact]
    public void ToResult_can_be_called_repeatedly_and_followed_by_more_adds()
    {
        var collector = new ErrorCollector();
        collector.Add("A", TestRules.NotEmpty);

        ValidationResult first = collector.ToResult();
        ValidationResult second = collector.ToResult();

        first.Errors.Length.Should().Be(1);
        second.Errors.Length.Should().Be(1);
        second.Errors[0].Path.Should().Be("A");

        collector.Add("B", TestRules.NotEmpty);
        ValidationResult third = collector.ToResult();

        third.Errors.Length.Should().Be(2);
        third.Errors[0].Path.Should().Be("A");
        third.Errors[1].Path.Should().Be("B");
    }

    [Fact]
    public void FromBitmask_handles_zero_single_multi_warnings_and_validation()
    {
        ValidationError[] templates =
        [
            new("A", TestRules.Weak),
            new("B", TestRules.NotEmpty),
            new("C", TestRules.Note),
        ];

        ErrorCollector.FromBitmask(0UL, templates).IsValid.Should().BeTrue();

        ValidationResult warningOnly = ErrorCollector.FromBitmask(0b101UL, templates);
        warningOnly.IsValid.Should().BeTrue();
        warningOnly.Errors.Length.Should().Be(2);
        warningOnly.Errors[0].Path.Should().Be("A");
        warningOnly.Errors[1].Path.Should().Be("C");

        ValidationResult singleWarning = ErrorCollector.FromBitmask(0b001UL, templates);
        singleWarning.IsValid.Should().BeTrue();
        singleWarning.Errors.Length.Should().Be(1);
        singleWarning.Errors[0].Path.Should().Be("A");

        ValidationResult mixed = ErrorCollector.FromBitmask(0b111UL, templates);
        mixed.IsValid.Should().BeFalse();
        mixed.Errors.Length.Should().Be(3);

        FluentActions.Invoking(() => ErrorCollector.FromBitmask(1UL, null!)).Should().ThrowExactly<ArgumentNullException>();
        FluentActions.Invoking(() => ErrorCollector.FromBitmask(1UL << 3, templates)).Should().ThrowExactly<ArgumentOutOfRangeException>();
    }
}
