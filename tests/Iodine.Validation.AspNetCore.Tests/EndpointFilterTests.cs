using System.Net;
using System.Text.Json;
using Iodine.Validation.AspNetCore;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Iodine.Validation.AspNetCore.Tests;

public class EndpointFilterTests
{
    private static readonly Order ValidOrder = new("Ada", new Address("London", "12345"), [new OrderLine("SKU1", 1)], null);

    private static readonly Order InvalidOrder = new("", new Address("London", "123456"), [new OrderLine("SKU1", 1)], null);

    [Fact]
    public async Task Valid_argument_reaches_the_handler()
    {
        await using TestApp app = await StartAsync(static _ => { });

        HttpResponseMessage response = await app.PostAsync("/orders", ValidOrder);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Invalid_argument_returns_400_with_errors_only_by_default()
    {
        await using TestApp app = await StartAsync(static _ => { });

        HttpResponseMessage response = await app.PostAsync("/orders", InvalidOrder);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");
        JsonElement problem = await Problem.ReadAsync(response);
        Problem.Section(problem, "errors").Keys.Should().Equal("Customer");
        problem.TryGetProperty("warnings", out _).Should().BeFalse();
    }

    [Fact]
    public async Task Status_code_and_warnings_are_configurable()
    {
        await using TestApp app = await StartAsync(static s => s.AddIodineValidation(static o =>
        {
            o.StatusCode = StatusCodes.Status422UnprocessableEntity;
            o.IncludeWarnings = true;
        }));

        HttpResponseMessage response = await app.PostAsync("/orders", InvalidOrder with { Note = "a very long note" });

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        response.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");
        JsonElement problem = await Problem.ReadAsync(response);
        problem.GetProperty("status").GetInt32().Should().Be(422);
        Problem.Section(problem, "errors").Keys.Should().Equal("Customer");
        Problem.Section(problem, "warnings").Should().ContainKey("Shipping.PostCode").WhoseValue.Should().Equal("Post code looks too long.");
        Problem.Section(problem, "info").Should().ContainKey("Note").WhoseValue.Should().Equal("Note is long.");
    }

    [Fact]
    public async Task Filter_replaces_Microsoft_Extensions_Validation_for_the_endpoint()
    {
        await using TestApp app = await StartAsync(
            static s => s.AddValidation().AddIodineValidators().AddIodineValidation(static o => o.StatusCode = 422));

        HttpResponseMessage response = await app.PostAsync("/orders", InvalidOrder);

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task Missing_optional_argument_is_not_validated()
    {
        await using TestApp app = await TestApp.StartAsync(
            Register,
            static a => a.MapPost("/optional", static (Order? order) => order is null ? "none" : "some").Validate<Order>());

        HttpResponseMessage response = await app.Client.PostAsync(new Uri("/optional", UriKind.Relative), null, TestContext.Current.CancellationToken);

        (await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).Should().Be("none");
    }

    [Fact]
    public async Task Null_struct_is_matched_by_its_parameter_type()
    {
        await using TestApp app = await TestApp.StartAsync(
            Register,
            static a => a.MapPost("/point", static (string? query, Point? point) => point is null ? "none" : "some").Validate<Point>());

        using var body = new StringContent("null", System.Text.Encoding.UTF8, "application/json");
        HttpResponseMessage response = await app.Client.PostAsync(new Uri("/point", UriKind.Relative), body, TestContext.Current.CancellationToken);

        (await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).Should().Be("none");
    }

    [Fact]
    public async Task Endpoint_without_the_validated_parameter_fails_loudly()
    {
        await using TestApp app = await TestApp.StartAsync(
            Register,
            static a => a.MapPost("/wrong", static (Basket basket) => "ok").Validate<Order>());

        Func<Task> act = () => app.PostAsync("/wrong", new Basket("SKU1"));

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*Validate<*Order>()*");
    }

    [Fact]
    public async Task Endpoint_without_the_validated_parameter_fails_even_when_an_unrelated_parameter_is_null()
    {
        await using TestApp app = await TestApp.StartAsync(
            Register,
            static a => a.MapPost("/wrong", static (Basket basket, string? search) => "ok").Validate<Order>());

        Func<Task> act = () => app.PostAsync("/wrong", new Basket("SKU1"));

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*Validate<*Order>()*");
    }

    [Fact]
    public async Task Endpoint_advertises_the_validation_problem_response()
    {
        await using TestApp app = await StartAsync(static s => s.AddIodineValidation(static o => o.StatusCode = 422));

        RouteEndpoint endpoint = app.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>().Single();

        endpoint.Metadata.OfType<IProducesResponseTypeMetadata>().Should().ContainSingle(m => m.StatusCode == 422 && m.Type == typeof(HttpValidationProblemDetails));
    }

    private static void Register(IServiceCollection services) =>
        services.AddSingleton<IValidator<Order>>(OrderValidator.Instance);

    private static Task<TestApp> StartAsync(Action<IServiceCollection> configure) =>
        TestApp.StartAsync(
            s =>
            {
                Register(s);
                configure(s);
            },
            static a => a.MapPost("/orders", static (Order order) => "accepted").Validate<Order>());
}
