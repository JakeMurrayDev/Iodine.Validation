using Iodine.Validation;
using Iodine.Validation.Testing;
using Microsoft.Extensions.DependencyInjection;

using var provider = new ServiceCollection().AddScoped<DirectoryService>().AddIodineValidators()
    .BuildServiceProvider(validateScopes: true);
using var scope = provider.CreateScope();
var validator = scope.ServiceProvider.GetRequiredService<IAsyncValidator<Signup>>();
(await validator.ValidateAsync(new Signup("available"))).ShouldNotHaveErrors();
var taken = await validator.ValidateAsync(new Signup("taken"));
taken.ShouldHaveError(SignupValidator.Paths.Name);
if (!taken.ToProblemDetails().Errors.ContainsKey("Name") || taken.ToBadRequest().FieldViolations.Single().Field != "Name")
{
    throw new InvalidOperationException("The integration packages lost the generated path.");
}

Console.WriteLine($"Validated with {typeof(Iodine.Validation.Blazor.Validator<Signup>)} on {Environment.Version}");

public sealed record Signup(string Name);

public sealed class DirectoryService
{
    public ValueTask<bool> IsFree(string? name, CancellationToken token) => new(name != "taken");
}

[Validator(Lifetime = ValidatorLifetime.Scoped)]
public sealed partial class SignupValidator(DirectoryService directory) : Validator<Signup>
{
    void Rules(RuleSet<Signup> r) => r.RuleFor(x => x.Name).NotEmpty().MustAsync(IsAvailable);

    private ValueTask<bool> IsAvailable(string? name, CancellationToken ct) => directory.IsFree(name, ct);
}
