namespace Iodine.Validation.Tests;

public sealed record CreateUser(string Email, int Age);

[Validator]
public sealed partial class CreateUserValidator : Validator<CreateUser>
{
    // Temporary until the generator emits TryValidate (ADR 0015).
    public Validated<CreateUser> SealForTest(CreateUser value) => Seal(value);
}

public class ScaffoldTests
{
    [Fact]
    public void Validator_can_seal_a_value()
    {
        var user = new CreateUser("a@b.c", 30);

        Validated<CreateUser> validated = new CreateUserValidator().SealForTest(user);

        Assert.Same(user, validated.Value);
    }

    [Fact]
    public void Sealing_does_not_allocate()
    {
        var user = new CreateUser("a@b.c", 30);
        var validator = new CreateUserValidator();

        AllocationAssert.NoAllocations(() => _ = validator.SealForTest(user));
    }
}
