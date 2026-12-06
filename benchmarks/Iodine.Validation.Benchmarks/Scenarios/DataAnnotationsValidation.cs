using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Validation;

namespace Iodine.Validation.Benchmarks.Scenarios;

public static class DataAnnotationsValidation
{
    private static readonly ServiceProvider Services = new ServiceCollection().AddValidation().BuildServiceProvider();

    private static readonly ValidationOptions Options = Services.GetRequiredService<IOptions<ValidationOptions>>().Value;

    public static IValidatableTypeInfo CreateUser { get; } = Resolve(typeof(DaCreateUser));

    public static IValidatableTypeInfo Order { get; } = Resolve(typeof(DaOrder));

    public static ValidateContext Validate(IValidatableTypeInfo type, object value)
    {
        var context = new ValidateContext { ValidationOptions = Options, ServiceProvider = Services };
        type.Validate(value, context);
        return context;
    }

    public static int ErrorCount(ValidateContext context)
    {
        int count = 0;
        if (context.ValidationErrors is { } errors)
        {
            foreach (var entry in errors)
            {
                count += entry.Value.Count;
            }
        }

        return count;
    }

    private static IValidatableTypeInfo Resolve(Type type) =>
        Options.TryGetValidatableTypeInfo(type, out IValidatableTypeInfo? info)
            ? info
            : throw new InvalidOperationException("Microsoft.Extensions.Validation has no generated metadata for " + type.Name + ".");
}
