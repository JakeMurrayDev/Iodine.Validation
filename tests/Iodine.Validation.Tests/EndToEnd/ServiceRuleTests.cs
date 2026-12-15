using Microsoft.Extensions.DependencyInjection;

namespace Iodine.Validation.Tests.EndToEnd;

public sealed record Reservation(string Email, int Seats);

public sealed class Availability
{
    public int Remaining { get; set; }

    public string? Taken { get; set; }

    public CancellationToken LastToken { get; private set; }

    public ValueTask<bool> IsFree(string email, CancellationToken token)
    {
        LastToken = token;
        return new(email != Taken);
    }
}

[Validator(Lifetime = ValidatorLifetime.Scoped)]
public sealed partial class ReservationValidator(Availability availability) : Validator<Reservation>
{
    void Rules(RuleSet<Reservation> r)
    {
        r.RuleFor(x => x.Seats).Must(seats => seats <= availability.Remaining);
        r.RuleFor(x => x.Email).NotEmpty().MustAsync(IsAvailable).WithMessage("Email is taken.");
    }

    private ValueTask<bool> IsAvailable(string? email, CancellationToken ct) => email is null ? new(false) : availability.IsFree(email, ct);
}

public sealed record Booking(int Seats);

[Validator(Lifetime = ValidatorLifetime.Scoped)]
public sealed partial class CapacityValidator : Validator<Booking>
{
    private readonly Availability _availability;

    public CapacityValidator(Availability availability) => _availability = availability;

    void Rules(RuleSet<Booking> r) => r.RuleFor(x => x.Seats).Must(HasCapacity);

    private bool HasCapacity(int seats) => seats <= _availability.Remaining;
}

public sealed record WaitlistEntry(string Email);

[Validator(Lifetime = ValidatorLifetime.Scoped)]
public sealed partial class WaitlistValidator(Availability availability) : Validator<WaitlistEntry>
{
    void Rules(RuleSet<WaitlistEntry> r) =>
        r.RuleFor(x => x.Email).When(_ => availability.Remaining == 0)
            .MustAsync((email, ct) => availability.IsFree(email!, ct));
}

public class ServiceRuleTests
{
    [Fact]
    public async Task Checks_use_the_current_scope_and_forward_the_token()
    {
        using ServiceProvider provider = new ServiceCollection().AddScoped<Availability>().AddIodineValidators()
            .BuildServiceProvider(validateScopes: true);
        using IServiceScope first = provider.CreateScope();
        using IServiceScope second = provider.CreateScope();
        Availability stock = first.ServiceProvider.GetRequiredService<Availability>();
        stock.Remaining = 1;
        stock.Taken = "a@example.org";
        var validator = first.ServiceProvider.GetRequiredService<ReservationValidator>();
        var other = second.ServiceProvider.GetRequiredService<IAsyncValidator<Reservation>>();
        var request = new Reservation(stock.Taken, 1);
        CancellationToken token = TestContext.Current.CancellationToken;

        ValidationResult duplicate = await validator.ValidateAsync(request, cancellationToken: token);
        ValidationResult full = await other.ValidateAsync(request, token);

        duplicate.Errors.ToArray().Should().ContainSingle().Which.FormatMessage().Should().Be("Email is taken.");
        stock.LastToken.Should().Be(token);
        full.Errors.ToArray().Should().ContainSingle().Which.Path.Should().Be("Seats");
        stock.Taken = null;
        (await validator.IsValidAsync(request, token)).Should().BeTrue();
    }

    [Fact]
    public async Task Condition_and_async_lambda_read_the_injected_service_at_validation_time()
    {
        var stock = new Availability { Remaining = 1, Taken = "a@example.org" };
        var validator = new WaitlistValidator(stock);
        var entry = new WaitlistEntry(stock.Taken);
        CancellationToken token = TestContext.Current.CancellationToken;

        (await validator.IsValidAsync(entry, token)).Should().BeTrue();
        stock.Remaining = 0;
        (await validator.IsValidAsync(entry, token)).Should().BeFalse();
        stock.LastToken.Should().Be(token);
    }

    [Fact]
    public void Instance_checks_allocate_nothing_on_success()
    {
        var stock = new Availability { Remaining = 1 };
        var request = new Reservation("a@example.org", 1);
        var sync = new CapacityValidator(stock);
        var booking = new Booking(1);
        var validator = new ReservationValidator(stock);
        CancellationToken token = TestContext.Current.CancellationToken;
        bool valid = false;

        AllocationAssert.NoAllocations(() =>
        {
            ValueTask<ValidationResult> pending = validator.ValidateAsync(request, cancellationToken: token);
            valid = pending.IsCompletedSuccessfully && pending.Result.IsValid && sync.Validate(booking).IsValid && sync.IsValid(booking);
        });

        valid.Should().BeTrue();
        stock.Remaining = 0;
        sync.IsValid(booking).Should().BeFalse();
    }
}
