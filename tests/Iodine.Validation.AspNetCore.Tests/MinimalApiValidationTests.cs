using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

namespace Iodine.Validation.AspNetCore.Tests;

public class MinimalApiValidationTests
{
    private static readonly Order ValidOrder = new("Ada", new Address("London", "12345"), [new OrderLine("SKU1", 1)], null);

    private static readonly Order InvalidOrder = new("", new Address("", "123456"), [new OrderLine("", 0), new OrderLine("SKU2", 1)], "a very long note");

    [Fact]
    public async Task Valid_body_reaches_the_handler()
    {
        await using TestApp app = await StartOrdersAsync(static s => s.AddIodineValidators());

        HttpResponseMessage response = await app.PostAsync("/orders", ValidOrder);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).Should().Be("accepted Ada");
    }

    [Fact]
    public async Task Invalid_body_is_rejected_with_errors_keyed_by_path()
    {
        await using TestApp app = await StartOrdersAsync(static s => s.AddIodineValidators());

        HttpResponseMessage response = await app.PostAsync("/orders", InvalidOrder);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        JsonElement problem = await Problem.ReadAsync(response);
        problem.GetProperty("status").GetInt32().Should().Be(400);
        Dictionary<string, string[]> errors = Problem.Section(problem, "errors");
        errors.Keys.Should().BeEquivalentTo("Customer", "Shipping.City", "Lines[0].Sku", "Lines[0].Quantity");
        errors["Customer"].Should().Equal("Customer is required.");
    }

    [Fact]
    public async Task Warnings_and_information_never_fail_a_request()
    {
        await using TestApp app = await StartOrdersAsync(static s => s.AddIodineValidators());

        HttpResponseMessage response = await app.PostAsync("/orders", ValidOrder with { Shipping = new Address("London", "123456"), Note = "a very long note" });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Object_level_errors_use_the_empty_path()
    {
        await using TestApp app = await StartOrdersAsync(static s => s.AddIodineValidators());

        HttpResponseMessage response = await app.PostAsync("/orders", ValidOrder with { Lines = [new("SKU1", 1), new("SKU2", 1), new("SKU3", 1)] });

        Dictionary<string, string[]> errors = Problem.Section(await Problem.ReadAsync(response), "errors");
        errors.Should().ContainKey(string.Empty).WhoseValue.Should().Equal("Too many lines.");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Iodine_runs_whether_AddValidation_is_called_before_or_after(bool addValidationFirst)
    {
        await using TestApp app = await StartOrdersAsync(s =>
        {
            if (addValidationFirst)
            {
                s.AddValidation();
            }

            s.AddIodineValidators();
            if (!addValidationFirst)
            {
                s.AddValidation();
            }
        });

        HttpResponseMessage response = await app.PostAsync("/orders", InvalidOrder);

        Problem.Section(await Problem.ReadAsync(response), "errors").Keys.Should().Contain("Lines[0].Sku");
    }

    [Fact]
    public async Task Types_without_an_Iodine_validator_fall_through_to_data_annotations()
    {
        await using TestApp app = await TestApp.StartAsync(
            static s => s.AddValidation().AddIodineValidators(),
            static a => a.MapPost("/contacts", static (Contact contact) => "ok"));

        HttpResponseMessage response = await app.PostAsync("/contacts", new Contact { Name = "too long" });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        Problem.Section(await Problem.ReadAsync(response), "errors").Keys.Should().Equal("Name");
    }

    [Fact]
    public async Task Paths_follow_the_validators_path_naming()
    {
        await using TestApp app = await TestApp.StartAsync(
            static s => s.AddIodineValidators(),
            static a => a.MapPost("/signups", static (Signup signup) => "ok"));

        HttpResponseMessage response = await app.PostAsync("/signups", new Signup("", ""));

        Problem.Section(await Problem.ReadAsync(response), "errors").Keys.Should().BeEquivalentTo("userName", "e_mail");
    }

    [Fact]
    public async Task Struct_and_nullable_parameters_are_validated()
    {
        await using TestApp body = await TestApp.StartAsync(
            static s => s.AddIodineValidators(),
            static a => a.MapPost("/points", static (Point? point) => point is null ? "none" : "ok"));

        (await body.PostAsync("/points", new Point(-1, 0))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await body.PostAsync("/points", new Point(1, 0))).StatusCode.Should().Be(HttpStatusCode.OK);
        Problem.Section(await Problem.ReadAsync(await body.PostAsync("/points", new Point(-1, 0))), "errors").Keys.Should().Equal("X");
    }

    [Fact]
    public async Task Messages_use_the_registered_formatter()
    {
        await using TestApp app = await StartOrdersAsync(static s => s
            .AddIodineValidators()
            .AddSingleton<IValidationMessageFormatter>(new DictionaryMessageFormatter(new Dictionary<string, string> { ["NotEmpty_Error"] = "{PropertyName} fehlt." })));

        HttpResponseMessage response = await app.PostAsync("/orders", InvalidOrder);

        Problem.Section(await Problem.ReadAsync(response), "errors")["Lines[0].Sku"].Should().Equal("Sku fehlt.");
    }

    [Fact]
    public async Task Scoped_validators_are_resolved_from_the_request_scope()
    {
        await using TestApp app = await TestApp.StartAsync(
            static s => s.AddScoped<SkuCatalog>().AddIodineValidators(),
            static a => a.MapPost("/baskets", static (Basket basket, [FromServices] SkuCatalog catalog, [FromServices] IValidator<Basket> validator) =>
                ReferenceEquals(((BasketValidator)validator).Catalog, catalog) ? "same scope" : "different scope"));

        int before = SkuCatalog.Created;
        HttpResponseMessage first = await app.PostAsync("/baskets", new Basket("SKU1"));
        HttpResponseMessage second = await app.PostAsync("/baskets", new Basket("SKU2"));
        HttpResponseMessage invalid = await app.PostAsync("/baskets", new Basket(""));

        (await first.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).Should().Be("same scope");
        (await second.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).Should().Be("same scope");
        invalid.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (SkuCatalog.Created - before).Should().Be(3);
    }

    private static Task<TestApp> StartOrdersAsync(Action<IServiceCollection> services) =>
        TestApp.StartAsync(services, static a => a.MapPost("/orders", static (Order order) => "accepted " + order.Customer));
}
