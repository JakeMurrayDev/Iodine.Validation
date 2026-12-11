namespace Iodine.Validation.Tests.Results;

public class PathLookupTests
{
    private static readonly RuleDescriptor Required = TestRules.Create("Required");

    private static readonly RuleDescriptor Format = TestRules.Create("Format");

    private static bool s_found;

    private static int s_count;

    private static ValidationError s_error;

    private static ValidationResult Result()
    {
        var collector = new ErrorCollector();
        collector.Add("Password", TestRules.Weak);
        collector.Add("Email", Required);
        collector.Add("Lines[0].Sku", Required);
        collector.Add("Email", Format);
        collector.Add("Emails", Required);
        collector.Add("", TestRules.NotEmpty);
        collector.Add("Password", Required);
        return collector.ToResult();
    }

    [Fact]
    public void TryGetFirst_finds_the_first_issue_at_the_exact_path()
    {
        ValidationResult result = Result();

        result.TryGetFirst("Email", out ValidationError email).Should().BeTrue();
        email.Rule.Should().BeSameAs(Required);
        result.TryGetFirst("Lines[0].Sku", out ValidationError sku).Should().BeTrue();
        sku.Path.Should().Be("Lines[0].Sku");
        result.TryGetFirst("", out ValidationError root).Should().BeTrue();
        root.Rule.Should().BeSameAs(TestRules.NotEmpty);
        result.TryGetFirst("Lines[0]", out ValidationError missing).Should().BeFalse();
        missing.Should().Be(default(ValidationError));
        default(ValidationResult).TryGetFirst("Email", out _).Should().BeFalse();
    }

    [Fact]
    public void Lookups_count_every_severity()
    {
        ValidationResult result = Result();

        result.TryGetFirst("Password", out ValidationError first).Should().BeTrue();
        first.Severity.Should().Be(Severity.Warning, "the warning was found before the error");
        result.HasErrors("Password").Should().BeTrue();

        var collector = new ErrorCollector();
        collector.Add("Password", TestRules.Weak);
        ValidationResult warned = collector.ToResult();
        warned.IsValid.Should().BeTrue();
        warned.HasErrors("Password").Should().BeTrue();
    }

    [Fact]
    public void HasErrors_matches_exact_paths_only()
    {
        ValidationResult result = Result();

        result.HasErrors("Email").Should().BeTrue();
        result.HasErrors("Emails").Should().BeTrue();
        result.HasErrors("Lines").Should().BeFalse();
        result.HasErrors("email").Should().BeFalse("paths compare ordinally");
        default(ValidationResult).HasErrors("").Should().BeFalse();
    }

    [Fact]
    public void ErrorsFor_enumerates_the_same_issues_as_ForPath()
    {
        ValidationResult result = Result();

        foreach (string path in new[] { "Email", "Password", "Lines[0].Sku", "", "Missing" })
        {
            var found = new List<ValidationError>();
            foreach (ValidationError error in result.ErrorsFor(path))
            {
                found.Add(error);
            }

            found.Should().Equal(result.ForPath(path));
        }

        PathErrorEnumerator empty = default(ValidationResult).ErrorsFor("Email");
        empty.MoveNext().Should().BeFalse();
        empty.MoveNext().Should().BeFalse();
    }

    [Fact]
    public void Paired_results_forward_the_lookups()
    {
        var collector = new ErrorCollector();
        collector.Add("Email", Required);
        collector.Add("Email", Format);
        ValidationResult result = collector.ToResult();
        var paired = new ValidationResult<string>("x", result);

        paired.TryGetFirst("Email", out ValidationError first).Should().BeTrue();
        first.Rule.Should().BeSameAs(Required);
        paired.HasErrors("Email").Should().BeTrue();
        paired.HasErrors("Name").Should().BeFalse();
        int count = 0;
        foreach (ValidationError error in paired.ErrorsFor("Email"))
        {
            error.Path.Should().Be("Email");
            count++;
        }

        count.Should().Be(2);
    }

    [Fact]
    public void Lookups_reject_a_null_path()
    {
        ValidationResult result = Result();

        FluentActions.Invoking(() => result.TryGetFirst(null!, out _)).Should().ThrowExactly<ArgumentNullException>();
        FluentActions.Invoking(() => result.HasErrors(null!)).Should().ThrowExactly<ArgumentNullException>();
        FluentActions.Invoking(() => result.ErrorsFor(null!)).Should().ThrowExactly<ArgumentNullException>();
    }

    [Fact]
    public void Lookups_allocate_nothing()
    {
        ValidationResult result = Result();

        AllocationAssert.NoAllocations(() =>
        {
            s_found = result.TryGetFirst("Lines[0].Sku", out s_error);
            s_found &= result.HasErrors("Email");
            s_found &= !result.HasErrors("Missing");
            int count = 0;
            foreach (ValidationError error in result.ErrorsFor("Email"))
            {
                count += error.Path.Length;
            }

            s_count = count;
        });

        s_found.Should().BeTrue();
        s_error.Path.Should().Be("Lines[0].Sku");
        s_count.Should().Be(10);
    }
}
