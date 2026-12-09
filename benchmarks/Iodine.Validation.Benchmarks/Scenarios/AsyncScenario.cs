using FluentValidation;

namespace Iodine.Validation.Benchmarks.Scenarios;

public static class EmailDirectory
{
    private const string Taken = "taken@example.com";

    [Rule(Message = "{DisplayName} is already registered.")]
    public static ValueTask<bool> EmailIsFree(string? email, CancellationToken cancellationToken) =>
        new(!string.Equals(email, Taken, StringComparison.OrdinalIgnoreCase));
}

[Validator]
public sealed partial class AsyncCreateUserValidator : Validator<CreateUser>
{
    static void Rules(RuleSet<CreateUser> r)
    {
        r.RuleFor(x => x.Name).NotEmpty().MaximumLength(50);
        r.RuleFor(x => x.Email).NotEmpty().EmailAddress().EmailIsFree();
        r.RuleFor(x => x.Password).NotEmpty().MinimumLength(8);
        r.RuleFor(x => x.Age).InclusiveBetween(18, 120);
    }
}

public sealed class FluentAsyncCreateUserValidator : AbstractValidator<CreateUser>
{
    public FluentAsyncCreateUserValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;
        RuleFor(x => x.Name).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MustAsync((email, ct) => EmailDirectory.EmailIsFree(email, ct).AsTask());
        RuleFor(x => x.Password).NotEmpty().MinimumLength(8);
        RuleFor(x => x.Age).InclusiveBetween(18, 120);
    }

    public static FluentAsyncCreateUserValidator Instance { get; } = new();
}

public static class HandWrittenAsync
{
    public static async ValueTask<bool> IsValidAsync(CreateUser user, CancellationToken cancellationToken) =>
        HandWritten.IsValid(user) && await EmailDirectory.EmailIsFree(user.Email, cancellationToken).ConfigureAwait(false);
}

[Validator]
public sealed partial class AsyncOrderValidator : Validator<Order>
{
    static void Rules(RuleSet<Order> r)
    {
        r.RuleFor(x => x.Email).EmailIsFree();
        r.RuleForEach(x => x.Lines).SetValidator<OrderLineValidator>();
    }
}
