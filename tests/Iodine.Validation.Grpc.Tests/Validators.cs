namespace Iodine.Validation.Grpc.Tests;

[Validator(PathNaming = PathNaming.Proto)]
public sealed partial class SignupValidator : Validator<Signup>
{
    static void Rules(RuleSet<Signup> r)
    {
        r.RuleFor(x => x.UserName).NotEmpty();
        r.RuleFor(x => x.EmailAddress).MaximumLength(10).WithSeverity(Severity.Warning);
        r.RuleForEach(x => x.Tags).SetValidator<TagValidator>();
    }
}

[Validator(PathNaming = PathNaming.Proto)]
public sealed partial class TagValidator : Validator<Tag>
{
    static void Rules(RuleSet<Tag> r) => r.RuleFor(x => x.TagName).NotEmpty();
}
