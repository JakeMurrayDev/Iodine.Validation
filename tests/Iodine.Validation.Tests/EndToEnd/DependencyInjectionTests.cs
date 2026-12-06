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

    [Fact]
    public void AddIodineValidators_registers_async_validators_only_as_IAsyncValidator()
    {
        using ServiceProvider provider = new ServiceCollection().AddIodineValidators().BuildServiceProvider();
        using IServiceScope scope = provider.CreateScope();

        Async.AccountValidator account = scope.ServiceProvider.GetRequiredService<Async.AccountValidator>();

        scope.ServiceProvider.GetRequiredService<IAsyncValidator<Async.Account>>().Should().BeSameAs(account);
        scope.ServiceProvider.GetService<IValidator<Async.Account>>().Should().BeNull();
        provider.GetRequiredService<IAsyncValidator<Async.Signup>>().Should().BeSameAs(provider.GetRequiredService<Async.SignupValidator>());
        provider.GetRequiredService<IAsyncValidator<Order>>().Should().BeSameAs(provider.GetRequiredService<OrderValidator>());
    }
}
