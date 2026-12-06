using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.Options;

namespace Iodine.Validation.AspNetCore;

internal sealed class IodineJsonOptionsSetup : IConfigureOptions<JsonOptions>
{
    public void Configure(JsonOptions options) =>
        options.SerializerOptions.TypeInfoResolverChain.Add(IodineProblemJsonContext.Default);
}
