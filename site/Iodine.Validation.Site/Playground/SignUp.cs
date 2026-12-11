using System.Text.RegularExpressions;

namespace Iodine.Validation.Site.Playground;

public sealed class SignUp
{
    public string? UserName { get; set; }

    public string? Email { get; set; }

    public string? Password { get; set; }

    public string? ConfirmPassword { get; set; }

    public string? Website { get; set; }
}

public static partial class SignUpPatterns
{
    public static readonly Regex UserName = UserNamePattern();

    public static readonly Regex Digit = DigitPattern();

    [GeneratedRegex("^[a-z0-9_]+$")]
    private static partial Regex UserNamePattern();

    [GeneratedRegex("[0-9]")]
    private static partial Regex DigitPattern();
}

public static class Accounts
{
    public static readonly string[] Taken = ["admin", "root", "iodine"];

    [Rule(Message = "{DisplayName} is already taken.")]
    public static async ValueTask<bool> Available(string? userName, CancellationToken cancellationToken)
    {
        await Task.Delay(300, cancellationToken);
        return userName is null || Array.IndexOf(Taken, userName) < 0;
    }
}

[Validator]
public sealed partial class SignUpValidator : Validator<SignUp>
{
    static void Rules(RuleSet<SignUp> r)
    {
        r.RuleFor(x => x.UserName).WithName("User name").NotEmpty().MinimumLength(3).MaximumLength(20)
            .Matches(SignUpPatterns.UserName).WithMessage("Use lowercase letters, digits and underscores.")
            .Available();
        r.RuleFor(x => x.Email).NotEmpty().EmailAddress();
        r.RuleFor(x => x.Password).NotEmpty().MinimumLength(8);
        r.RuleFor(x => x.Password).Matches(SignUpPatterns.Digit)
            .WithMessage("A digit would make the password stronger.").WithSeverity(Severity.Warning);
        r.RuleFor(x => x.ConfirmPassword).Must((s, confirm) => confirm == s.Password).WithMessage("The passwords don't match.");
        r.RuleFor(x => x.Website).When(x => !string.IsNullOrEmpty(x.Website)).Url();
    }
}
