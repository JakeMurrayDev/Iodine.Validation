using Iodine.Validation.Testing;
using Iodine.Validation.Tests.Async;

namespace Iodine.Validation.Tests.Assertions;

public class AsyncValidatorAssertionTests
{
    private static Signup Valid() => new("ada@example.com", "Ada", "GB1", new Location("Leeds", "6AB"), ["a"], 30);

    [Fact]
    public async Task Should_accept_async_returns_the_validated_value()
    {
        Script.Begin();
        Signup signup = Valid();

        Validated<Signup> validated = await SignupValidator.Instance.ShouldAcceptAsync(signup, TestContext.Current.CancellationToken);

        validated.Value.Should().BeSameAs(signup);
    }

    [Fact]
    public async Task Should_accept_async_allows_warnings()
    {
        Script.Begin();

        Validated<Signup> validated = await SignupValidator.Instance.ShouldAcceptAsync(Valid() with { Age = 16 }, TestContext.Current.CancellationToken);

        validated.Value.Age.Should().Be(16);
    }

    [Fact]
    public async Task Should_accept_async_fails_with_the_async_errors()
    {
        Script.Begin();

        Func<Task> act = async () => await SignupValidator.Instance.ShouldAcceptAsync(Valid() with { Email = Registry.Taken }, TestContext.Current.CancellationToken);

        (await act.Should().ThrowAsync<ValidationAssertionException>()).Which.Message
            .Should().StartWith("Expected the value to be valid, but found 1 error.").And.Contain("EmailIsFree");
    }

    [Fact]
    public async Task Should_reject_async_returns_the_result_with_the_async_errors()
    {
        Script.Begin();

        ValidationResult result = await SignupValidator.Instance.ShouldRejectAsync(Valid() with { Email = Registry.Taken }, TestContext.Current.CancellationToken);

        result.ShouldHaveError("Email", "EmailIsFree");
    }

    [Fact]
    public async Task Should_reject_async_fails_when_the_value_is_valid()
    {
        Script.Begin();

        Func<Task> act = async () => await SignupValidator.Instance.ShouldRejectAsync(Valid(), TestContext.Current.CancellationToken);

        (await act.Should().ThrowAsync<ValidationAssertionException>()).Which.Message
            .Should().StartWith("Expected the value to be invalid, but found no errors.");
    }

    [Fact]
    public async Task Async_assertions_pass_the_token_to_async_rules()
    {
        ScriptContext script = Script.Begin();
        using var cancellation = new CancellationTokenSource();

        await SignupValidator.Instance.ShouldAcceptAsync(Valid(), cancellation.Token);

        script.Calls.Should().NotBeEmpty();
        script.Tokens.Should().Equal(script.Calls);
    }

    [Fact]
    public async Task Async_assertions_reject_a_null_validator()
    {
        Func<Task> accept = async () => await ((IAsyncValidator<Signup>)null!).ShouldAcceptAsync(Valid(), TestContext.Current.CancellationToken);
        Func<Task> reject = async () => await ((IAsyncValidator<Signup>)null!).ShouldRejectAsync(Valid(), TestContext.Current.CancellationToken);

        await accept.Should().ThrowAsync<ArgumentNullException>();
        await reject.Should().ThrowAsync<ArgumentNullException>();
    }
}
