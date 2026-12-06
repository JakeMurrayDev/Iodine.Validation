using System;
using System.ComponentModel;
using Iodine.Validation;
using Iodine.Validation.AspNetCore;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
#if NET11_0_OR_GREATER
using Microsoft.Extensions.Validation;
#endif

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Registers the ASP.NET Core integration of Iodine.Validation.
/// </summary>
public static class IodineAspNetCoreServiceCollectionExtensions
{
    /// <summary>
    /// Adds the ASP.NET Core integration of Iodine.Validation and configures how results are reported over HTTP.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configure">Configures the options; <see langword="null"/> to keep the defaults.</param>
    /// <returns>The same service collection.</returns>
    /// <remarks>
    /// On .NET 11 and later, validators registered with <c>AddIodineValidators()</c> also run through
    /// Microsoft.Extensions.Validation, so Minimal API parameters and Blazor's <c>DataAnnotationsValidator</c> use them.
    /// The generated <c>AddIodineValidators()</c> calls this method, so calling it again is needed only to configure options.
    /// It also adds JSON serialization metadata for validation problems to the HTTP JSON options, after any resolvers already
    /// configured, so problems serialize when reflection-based serialization is disabled, as in NativeAOT applications.
    /// </remarks>
    public static IServiceCollection AddIodineValidation(this IServiceCollection services, Action<IodineValidationOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddOptions<IodineValidationOptions>();
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IConfigureOptions<JsonOptions>, IodineJsonOptionsSetup>());
        if (configure is not null)
        {
            services.Configure(configure);
        }

#if NET11_0_OR_GREATER
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IPostConfigureOptions<ValidationOptions>, IodineValidationOptionsSetup>());
#endif
        return services;
    }

    /// <summary>
    /// Makes the registered validator of <typeparamref name="T"/> available to Microsoft.Extensions.Validation.
    /// </summary>
    /// <typeparam name="T">The type of the validated values.</typeparam>
    /// <param name="services">The service collection.</param>
    /// <returns>The same service collection.</returns>
    /// <remarks>
    /// The generated <c>AddIodineValidators()</c> calls this method for every generated validator. Call it yourself only
    /// for a hand-written validator. Calling it more than once for the same type has no further effect.
    /// Async validation resolves <see cref="IAsyncValidator{T}"/>, which every generated validator implements; synchronous
    /// validation resolves <see cref="IValidator{T}"/>, which validators with async rules don't implement.
    /// </remarks>
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public static IServiceCollection AddIodineValidatable<T>(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddIodineValidation();
#if NET11_0_OR_GREATER
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IodineValidatable, IodineValidatableTypeInfo<T>>());
#endif
        return services;
    }
}
