using System.Net;
using Iodine.Validation.AspNetCore;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Iodine.Validation.AspNetCore.Tests;

public class AsyncValidationTests
{
    private static readonly Registration Free = new("ada", "ada@example.com");

    private static readonly Registration Taken = new("taken", "ada@example.com");

    [Fact]
    public void Validator_with_async_rules_is_registered_only_as_an_async_validator()
    {
        using ServiceProvider services = new ServiceCollection().AddIodineValidators().BuildServiceProvider();

        services.GetService<IAsyncValidator<Registration>>().Should().BeOfType<RegistrationValidator>();
        services.GetService<IValidator<Registration>>().Should().BeNull();
    }

    [Fact]
    public async Task Endpoint_filter_awaits_async_rules_and_returns_their_errors()
    {
        await using TestApp app = await TestApp.StartAsync(
            static s => s.AddIodineValidators(),
            static a => a.MapPost("/registrations", static (Registration registration) => "ok").Validate<Registration>());

        HttpResponseMessage rejected = await app.PostAsync("/registrations", Taken);
        HttpResponseMessage accepted = await app.PostAsync("/registrations", Free);

        rejected.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        Problem.Section(await Problem.ReadAsync(rejected), "errors").Should().ContainKey("UserName")
            .WhoseValue.Should().Equal("User name is taken.");
        accepted.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Minimal_api_validation_awaits_async_rules()
    {
        await using TestApp app = await TestApp.StartAsync(
            static s => s.AddValidation().AddIodineValidators(),
            static a => a.MapPost("/registrations", static (Registration registration) => "ok"));

        HttpResponseMessage rejected = await app.PostAsync("/registrations", Taken);
        HttpResponseMessage accepted = await app.PostAsync("/registrations", Free);

        rejected.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        Problem.Section(await Problem.ReadAsync(rejected), "errors").Keys.Should().Equal("UserName");
        accepted.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Endpoint_filter_still_runs_validators_without_async_rules()
    {
        await using TestApp app = await TestApp.StartAsync(
            static s => s.AddIodineValidators(),
            static a => a.MapPost("/orders", static (Order order) => "ok").Validate<Order>());

        HttpResponseMessage response = await app.PostAsync("/orders", new Order("", new Address("London", null), [], null));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        Problem.Section(await Problem.ReadAsync(response), "errors").Keys.Should().Contain("Customer");
    }
}
