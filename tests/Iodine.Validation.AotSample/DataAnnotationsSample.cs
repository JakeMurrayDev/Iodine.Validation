using System.ComponentModel.DataAnnotations;
using Iodine.Validation;

internal static class DataAnnotationsSample
{
    public static bool Run()
    {
        var valid = new Signup("ada", "ada@example.com", 36, "EUR", [new SignupLine("A", 1), new SignupLine("B", 2)]);
        var invalid = new Signup("", "nope", 7, "eur", [new SignupLine("A", 1), new SignupLine("A", 2)]);

        var ok = SignupValidator.Instance.Validate(valid);
        var bad = SignupValidator.Instance.Validate(invalid);
        if (!ok.IsValid || bad.IsValid)
        {
            Console.WriteLine("AOT FAILED: unexpected DataAnnotations validity");
            return false;
        }

        string[] expected = ["UserName:NotEmpty", "Email:EmailAddress", "Age:InclusiveBetween", "Currency:Matches", "Lines:Unique"];
        string[] actual = new string[bad.Errors.Length];
        for (int i = 0; i < actual.Length; i++)
        {
            actual[i] = bad.Errors[i].Path + ":" + bad.Errors[i].Code;
            Console.WriteLine(bad.Errors[i].Path + ": " + bad.Errors[i].FormatMessage());
        }

        if (!expected.AsSpan().SequenceEqual(actual))
        {
            Console.WriteLine("AOT FAILED: DataAnnotations issues were " + string.Join(", ", actual));
            return false;
        }

        return true;
    }
}

internal sealed record SignupLine(string Sku, int Quantity);

internal sealed record Signup(
    [Required, StringLength(20), Display(Name = "User name")] string UserName,
    [Required, EmailAddress] string Email,
    [Range(18, 120)] int Age,
    [RegularExpression("[A-Z]{3}")] string? Currency,
    List<SignupLine> Lines);

[Validator]
internal sealed partial class SignupValidator : Validator<Signup>
{
    static void Rules(RuleSet<Signup> r)
    {
        r.IncludeDataAnnotations();
        r.RuleFor(x => x.Lines).Unique(line => line.Sku);
    }
}
