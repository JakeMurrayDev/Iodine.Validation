#if NET11_0_OR_GREATER
using System.Collections.Generic;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Validation;

namespace Iodine.Validation.AspNetCore;

internal sealed class IodineValidationOptionsSetup : IPostConfigureOptions<ValidationOptions>
{
    private readonly IEnumerable<IodineValidatable> _types;

    public IodineValidationOptionsSetup(IEnumerable<IodineValidatable> types) => _types = types;

    public void PostConfigure(string? name, ValidationOptions options)
    {
        options.Resolvers.Insert(0, new IodineValidatableInfoResolver(_types));
    }
}
#endif
