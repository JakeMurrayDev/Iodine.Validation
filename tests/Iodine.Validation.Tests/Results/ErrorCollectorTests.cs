namespace Iodine.Validation.Tests.Results;

public class ErrorCollectorTests
{
    [Fact]
    public void Empty_collector_has_no_issues_and_produces_the_default_result()
    {
        var collector = new ErrorCollector();

        ValidationResult result = collector.ToResult();

        Assert.Equal(0, collector.Count);
        Assert.Equal(0, collector.ErrorCount);
        Assert.True(result.IsValid);
        Assert.True(result.Errors.IsEmpty);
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

        Assert.Equal(37, collector.Count);
        Assert.Equal(37, errors.Length);
        for (int i = 0; i < errors.Length; i++)
        {
            Assert.Equal("P" + i, errors[i].Path);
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

        Assert.Equal(4, collector.Count);
        Assert.Equal(2, collector.ErrorCount);
    }

    [Fact]
    public void Add_keeps_the_attempted_value()
    {
        var collector = new ErrorCollector();

        collector.Add("Age", TestRules.NotEmpty, 42);

        ValidationError error = collector.ToResult().Errors[0];
        Assert.Equal(42, error.AttemptedValue);
        Assert.Same(TestRules.NotEmpty, error.Rule);
        Assert.Equal(Severity.Error, error.Severity);
        Assert.Equal("NotEmpty", error.Code);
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
        Assert.Equal("Name", errors[0].Path);
        Assert.Equal("Address.City", errors[1].Path);
        Assert.Equal("x", errors[1].AttemptedValue);
        Assert.Equal("Address", errors[2].Path);
        Assert.Same(TestRules.Weak, errors[2].Rule);
        Assert.Equal("Address[3]", errors[3].Path);
        Assert.Equal("Address.Lines[1].Sku", errors[4].Path);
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
        Assert.Equal("Name", errors[0].Path);
        Assert.Equal("Lines[12].Sku", errors[1].Path);
        Assert.Equal(7, errors[1].AttemptedValue);
        Assert.Equal("Lines[12]", errors[2].Path);
        Assert.Equal("Lines[12][0]", errors[3].Path);
        Assert.Equal("Lines[12].Tags[1]", errors[4].Path);
    }

    [Fact]
    public void PrefixPaths_of_a_root_collection_starts_with_the_index()
    {
        var collector = new ErrorCollector();
        collector.Add("Sku", TestRules.NotEmpty);

        collector.PrefixPaths(0, string.Empty, 4);

        Assert.Equal("[4].Sku", collector.ToResult().Errors[0].Path);
    }

    [Fact]
    public void Nested_prefixes_compose_from_the_inside_out()
    {
        var collector = new ErrorCollector();
        collector.Add("Sku", TestRules.NotEmpty);
        collector.PrefixPaths(0, "Lines", 2);
        collector.PrefixPaths(0, "Order");

        Assert.Equal("Order.Lines[2].Sku", collector.ToResult().Errors[0].Path);
    }

    [Fact]
    public void PrefixPaths_is_a_no_op_when_nothing_was_added()
    {
        var collector = new ErrorCollector();

        collector.PrefixPaths(0, "Address");
        collector.PrefixPaths(0, "Lines", 1);

        Assert.Equal(0, collector.Count);
        Assert.True(collector.ToResult().Errors.IsEmpty);
    }

    [Fact]
    public void ToResult_with_an_error_is_Invalid_with_every_issue()
    {
        var collector = new ErrorCollector();
        collector.Add("A", TestRules.Weak);
        collector.Add("B", TestRules.NotEmpty);

        ValidationResult result = collector.ToResult();

        Assert.False(result.IsValid);
        Assert.True(result.TryGetValue(out Invalid invalid));
        Assert.Equal(2, invalid.Errors.Length);
        Assert.Equal(2, result.Errors.Length);
        Assert.Same(invalid, result.Value);
    }

    [Fact]
    public void ToResult_with_only_warnings_and_info_is_Valid_with_warnings()
    {
        var collector = new ErrorCollector();
        collector.Add("A", TestRules.Weak);
        collector.Add("B", TestRules.Note);

        ValidationResult result = collector.ToResult();

        Assert.True(result.IsValid);
        Assert.True(result.TryGetValue(out Valid valid));
        Assert.Equal(2, valid.Warnings.Length);
        Assert.Equal("A", valid.Warnings[0].Path);
        Assert.Equal(2, result.Errors.Length);
        Assert.IsType<Valid>(result.Value);
    }
}
