using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.DependencyInjection;

namespace Iodine.Validation.AspNetCore.Tests;

public class BlazorEditContextTests
{
    [Fact]
    public async Task DataAnnotationsValidator_path_runs_the_Iodine_validator()
    {
        using ServiceProvider services = new ServiceCollection().AddValidation().AddIodineValidators().BuildServiceProvider();
        var order = new Order("", new Address("", null), [new OrderLine("SKU1", 1)], null);
        var context = new EditContext(order);
        using IDisposable subscription = context.EnableDataAnnotationsValidation(services);

        bool valid = await context.ValidateAsync(TestContext.Current.CancellationToken);

        valid.Should().BeFalse();
        context.GetValidationMessages(context.Field(nameof(Order.Customer))).Should().Equal("Customer is required.");
        context.GetValidationMessages().Should().HaveCount(2);
    }

    [Fact]
    public async Task Valid_model_has_no_messages()
    {
        using ServiceProvider services = new ServiceCollection().AddIodineValidators().BuildServiceProvider();
        var context = new EditContext(new Order("Ada", new Address("London", null), [], null));
        using IDisposable subscription = context.EnableDataAnnotationsValidation(services);

        (await context.ValidateAsync(TestContext.Current.CancellationToken)).Should().BeTrue();
        context.GetValidationMessages().Should().BeEmpty();
    }

    [Fact]
    public async Task Async_rules_run_through_EditContext_ValidateAsync()
    {
        using ServiceProvider services = new ServiceCollection().AddIodineValidators().BuildServiceProvider();
        var context = new EditContext(new Registration("taken", "ada@example.com"));
        using IDisposable subscription = context.EnableDataAnnotationsValidation(services);

        (await context.ValidateAsync(TestContext.Current.CancellationToken)).Should().BeFalse();
        context.GetValidationMessages(context.Field(nameof(Registration.UserName))).Should().Equal("User name is taken.");
    }
}
