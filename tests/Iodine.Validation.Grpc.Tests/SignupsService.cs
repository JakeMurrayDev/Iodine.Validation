using Grpc.Core;

namespace Iodine.Validation.Grpc.Tests;

internal sealed class SignupsService : Signups.SignupsBase
{
    public override Task<Reply> Register(Signup request, ServerCallContext context) => Task.FromResult(new Reply { Count = 1 });

    public override async Task Watch(Signup request, IServerStreamWriter<Reply> responseStream, ServerCallContext context) =>
        await responseStream.WriteAsync(new Reply { Count = 1 }, context.CancellationToken);

    public override async Task<Reply> Upload(IAsyncStreamReader<Signup> requestStream, ServerCallContext context)
    {
        int count = 0;
        await foreach (Signup _ in requestStream.ReadAllAsync(context.CancellationToken))
        {
            count++;
        }

        return new Reply { Count = count };
    }

    public override async Task Chat(IAsyncStreamReader<Signup> requestStream, IServerStreamWriter<Reply> responseStream, ServerCallContext context)
    {
        int count = 0;
        await foreach (Signup _ in requestStream.ReadAllAsync(context.CancellationToken))
        {
            await responseStream.WriteAsync(new Reply { Count = ++count }, context.CancellationToken);
        }
    }

    public override Task<Reply> Echo(Unchecked request, ServerCallContext context) => Task.FromResult(new Reply { Count = 1 });
}
