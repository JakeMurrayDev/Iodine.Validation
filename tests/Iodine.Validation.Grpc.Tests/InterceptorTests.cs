using Google.Rpc;
using Grpc.Core;
using Grpc.AspNetCore.Server;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Iodine.Validation.Grpc.Tests;

public class InterceptorTests
{
    private static readonly Signup Valid = new() { UserName = "ada", Tags = { new Tag { TagName = "x" } } };

    private static readonly Signup Invalid = new() { UserName = "", Tags = { new Tag { TagName = "x" }, new Tag() } };

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Valid_unary_request_reaches_the_service()
    {
        await using TestApp app = await TestApp.StartAsync();

        Reply reply = await app.Client.RegisterAsync(Valid, cancellationToken: Token);

        reply.Count.Should().Be(1);
    }

    [Fact]
    public async Task Invalid_unary_request_fails_with_InvalidArgument_and_BadRequest_details()
    {
        await using TestApp app = await TestApp.StartAsync();

        RpcException exception = await AssertRejected(() => app.Client.RegisterAsync(Invalid, cancellationToken: Token).ResponseAsync);

        exception.Status.Detail.Should().Be(ValidationResultGrpcExtensions.DefaultMessage);
        BadRequest badRequest = exception.GetRpcStatus()!.GetDetail<BadRequest>();
        badRequest.FieldViolations.Select(v => v.Field).Should().Equal("user_name", "tags[1].tag_name");
        badRequest.FieldViolations.Select(v => v.Reason).Should().AllBe("NotEmpty");
        badRequest.FieldViolations[0].Description.Should().NotBeEmpty();
    }

    [Fact]
    public async Task Warnings_do_not_fail_a_call()
    {
        await using TestApp app = await TestApp.StartAsync();

        Reply reply = await app.Client.RegisterAsync(new Signup { UserName = "ada", EmailAddress = "much-too-long@example.com" }, cancellationToken: Token);

        reply.Count.Should().Be(1);
    }

    [Fact]
    public async Task Invalid_server_streaming_request_fails_before_the_service_runs()
    {
        await using TestApp app = await TestApp.StartAsync();
        using AsyncServerStreamingCall<Reply> call = app.Client.Watch(Invalid, cancellationToken: Token);

        await AssertRejected(() => call.ResponseStream.MoveNext(Token));
    }

    [Fact]
    public async Task Client_stream_messages_are_validated_as_they_are_read()
    {
        await using TestApp app = await TestApp.StartAsync();

        using AsyncClientStreamingCall<Signup, Reply> valid = app.Client.Upload(cancellationToken: Token);
        await valid.RequestStream.WriteAsync(Valid, Token);
        await valid.RequestStream.WriteAsync(Valid, Token);
        await valid.RequestStream.CompleteAsync();
        (await valid.ResponseAsync).Count.Should().Be(2);

        using AsyncClientStreamingCall<Signup, Reply> invalid = app.Client.Upload(cancellationToken: Token);
        await invalid.RequestStream.WriteAsync(Valid, Token);
        await invalid.RequestStream.WriteAsync(Invalid, Token);
        await invalid.RequestStream.CompleteAsync();
        RpcException exception = await AssertRejected(() => invalid.ResponseAsync);
        exception.GetRpcStatus()!.GetDetail<BadRequest>().FieldViolations.Should().HaveCount(2);
    }

    [Fact]
    public async Task Duplex_stream_fails_at_the_first_invalid_message()
    {
        await using TestApp app = await TestApp.StartAsync();
        using AsyncDuplexStreamingCall<Signup, Reply> call = app.Client.Chat(cancellationToken: Token);

        await call.RequestStream.WriteAsync(Valid, Token);
        (await call.ResponseStream.MoveNext(Token)).Should().BeTrue();
        call.ResponseStream.Current.Count.Should().Be(1);
        await call.RequestStream.WriteAsync(Invalid, Token);

        await AssertRejected(() => call.ResponseStream.MoveNext(Token));
    }

    [Fact]
    public async Task Request_without_a_validator_passes_by_default()
    {
        await using TestApp app = await TestApp.StartAsync();

        Reply reply = await app.Client.EchoAsync(new Unchecked(), cancellationToken: Token);

        reply.Count.Should().Be(1);
    }

    [Fact]
    public async Task Request_without_a_validator_fails_when_validators_are_required()
    {
        await using TestApp app = await TestApp.StartAsync(static o => o.RequireValidator = true);

        RpcException exception = (await FluentActions.Awaiting(() => app.Client.EchoAsync(new Unchecked(), cancellationToken: Token).ResponseAsync)
            .Should().ThrowAsync<RpcException>()).Which;

        exception.StatusCode.Should().Be(StatusCode.Internal);
        exception.Status.Detail.Should().Contain("Unchecked");
    }

    [Fact]
    public async Task Status_message_and_formatter_are_configurable()
    {
        var formatter = new DictionaryMessageFormatter(new Dictionary<string, string> { ["NotEmpty_Error"] = "Required." });
        await using TestApp app = await TestApp.StartAsync(
            static o => o.Message = "Bad signup.",
            s => s.AddSingleton<IValidationMessageFormatter>(formatter));

        RpcException exception = await AssertRejected(() => app.Client.RegisterAsync(Invalid, cancellationToken: Token).ResponseAsync);

        exception.Status.Detail.Should().Be("Bad signup.");
        exception.GetRpcStatus()!.GetDetail<BadRequest>().FieldViolations[0].Description.Should().Be("Required.");
    }

    [Fact]
    public async Task Registering_twice_adds_the_interceptor_once()
    {
        var services = new ServiceCollection();
        services.AddGrpc().AddIodineValidation().AddIodineValidation();
        using ServiceProvider provider = services.BuildServiceProvider();

        provider.GetRequiredService<IOptions<GrpcServiceOptions>>().Value.Interceptors.Should().ContainSingle();
    }

    private static async Task<RpcException> AssertRejected(Func<Task> call)
    {
        RpcException exception = (await FluentActions.Awaiting(call).Should().ThrowAsync<RpcException>()).Which;
        exception.StatusCode.Should().Be(StatusCode.InvalidArgument);
        return exception;
    }
}
