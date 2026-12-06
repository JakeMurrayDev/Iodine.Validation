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

        contract.Should().BeSameAs(validator);
        provider.GetRequiredService<OrderValidator>().Should().BeSameAs(validator);
        provider.GetRequiredService<IValidator<Address>>().Should().NotBeNull();
    }
}
