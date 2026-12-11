using Grpc.Net.Client;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Iodine.Validation.Grpc;

namespace Iodine.Validation.Grpc.Tests;

internal sealed class TestApp : IAsyncDisposable
{
    private readonly WebApplication _app;
    private readonly GrpcChannel _channel;

    private TestApp(WebApplication app)
    {
        _app = app;
        _channel = GrpcChannel.ForAddress(app.GetTestServer().BaseAddress, new GrpcChannelOptions
        {
            HttpHandler = app.GetTestServer().CreateHandler(),
        });
        Client = new Signups.SignupsClient(_channel);
    }

    public Signups.SignupsClient Client { get; }

    public static async Task<TestApp> StartAsync(Action<IodineGrpcValidationOptions>? configure = null, Action<IServiceCollection>? services = null)
    {
        WebApplicationBuilder builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddGrpc().AddIodineValidation(configure).AddIodineValidation();
        builder.Services.AddIodineValidators();
        services?.Invoke(builder.Services);
        WebApplication app = builder.Build();
        app.MapGrpcService<SignupsService>();
        await app.StartAsync(TestContext.Current.CancellationToken);
        return new TestApp(app);
    }

    public async ValueTask DisposeAsync()
    {
        _channel.Dispose();
        await _app.DisposeAsync();
    }
}
