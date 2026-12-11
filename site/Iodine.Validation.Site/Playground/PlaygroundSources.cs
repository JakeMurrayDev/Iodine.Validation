namespace Iodine.Validation.Site.Playground;

public static class PlaygroundSources
{
    public const string Validator = """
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
                r.RuleFor(x => x.ConfirmPassword).Must((s, confirm) => confirm == s.Password)
                    .WithMessage("The passwords don't match.");
                r.RuleFor(x => x.Website).When(x => !string.IsNullOrEmpty(x.Website)).Url();
            }
        }

        public static class Accounts
        {
            [Rule(Message = "{DisplayName} is already taken.")]
            public static async ValueTask<bool> Available(string? userName, CancellationToken cancellationToken)
            {
                await Task.Delay(300, cancellationToken);
                return userName is null || Array.IndexOf(Taken, userName) < 0;
            }
        }
        """;

    public const string Razor = """
        <Form ValidationMode="ValidationMode.OnSubmit" OnFormSubmit="OnSubmit">
            <Validator Model="model" OnValidated="OnValidated" />

            <FieldRoot Name="UserName">
                <FieldLabel>User name</FieldLabel>
                <FieldControl @bind-Value="model.UserName" />
                <FieldError />
            </FieldRoot>

            <FieldRoot Name="Password">
                <FieldLabel>Password</FieldLabel>
                <FieldControl @bind-Value="model.Password" type="password" />
                <FieldError />
                <FieldValidity Context="validity">
                    @foreach (string warning in validity.Warnings) { <p>@warning</p> }
                </FieldValidity>
            </FieldRoot>

            <FormErrorSummary />
            <Button type="submit">Create account</Button>
        </Form>

        @code {
            private readonly SignUp model = new();
        }
        """;
}
