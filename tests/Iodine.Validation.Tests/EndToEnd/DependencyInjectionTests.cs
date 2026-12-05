using Microsoft.Extensions.DependencyInjection;

namespace Iodine.Validation.Tests.EndToEnd;

public class DependencyInjectionTests
{
    [Fact]
    public void AddIodineValidators_registers_validators_and_their_interfaces()
    {
        using ServiceProvider provider = new ServiceCollection().AddIodineValidators().BuildServiceProvider();

        OrderValidator validator = provider.GetRequiredService<OrderValidator>();
        IValidator<Order> contract = provider.GetRequiredService<IValidator<Order>>();

        Assert.Same(validator, contract);
        Assert.Same(validator, provider.GetRequiredService<OrderValidator>());
        Assert.NotNull(provider.GetRequiredService<IValidator<Address>>());
    }
}
