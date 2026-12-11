namespace Iodine.Validation.Site.Pages;

public static class HomeSamples
{
    public const string Define = """
        [Validator]
        public sealed partial class CreateUserValidator : Validator<CreateUser>
        {
            static void Rules(RuleSet<CreateUser> r)
            {
                r.RuleFor(x => x.Email).NotEmpty().EmailAddress();
                r.RuleFor(x => x.Age).InclusiveBetween(18, 120);
            }
        }
        """;

    public const string Validate = """
        ValidationResult result = CreateUserValidator.Instance.Validate(user);

        if (result.IsValid)
        {
            return;   // nothing was allocated
        }

        foreach (ValidationError error in result.Errors)
        {
            Console.WriteLine($"{error.Path}: {error.FormatMessage()}");
        }
        """;

    public const string Read = """
        if (result.TryGetFirst(CreateUserValidator.Paths.Email, out ValidationError error))
        {
            emailMessage = error.FormatMessage();   // cached; later calls allocate nothing
        }

        bool ageHasIssues = result.HasErrors(CreateUserValidator.Paths.Age);
        """;

    public const string Blazor = """
        <Form OnFormSubmit="Save">
            <Validator Model="user" />

            <FieldRoot Name="Email">
                <FieldLabel>Email</FieldLabel>
                <FieldControl @bind-Value="user.Email" />
                <FieldError />
            </FieldRoot>

            <Button type="submit">Save</Button>
        </Form>
        """;
}
