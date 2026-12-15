using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Iodine.Validation;
using Iodine.Validation.AspNetCore;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;

WebApplicationBuilder builder = WebApplication.CreateSlimBuilder(args);
builder.WebHost.UseUrls("http://127.0.0.1:0");
builder.Logging.ClearProviders();
builder.Services.ConfigureHttpJsonOptions(static o => o.SerializerOptions.TypeInfoResolverChain.Insert(0, SampleJsonContext.Default));
builder.Services.AddScoped<Catalog>();
builder.Services.AddIodineValidators();
builder.Services.AddIodineValidation(static o =>
{
    o.StatusCode = StatusCodes.Status422UnprocessableEntity;
    o.IncludeWarnings = true;
});

WebApplication app = builder.Build();
app.MapPost("/orders", static (Order order) => "accepted " + order.Sku);
app.MapPost("/optional", static (Order? order) => order is null ? "missing" : "present").Validate<Order>();
app.MapPost("/filtered", static (Order order) => "accepted " + order.Sku).Validate<Order>();
app.MapPost("/manual", static (Order order, IValidator<Order> validator) =>
{
    ValidationResult result = validator.Validate(order);
    return result.IsValid ? Results.Ok() : result.ToProblem(includeWarnings: true);
}).DisableValidation();

await app.StartAsync();
string address = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First();
using var client = new HttpClient { BaseAddress = new Uri(address) };

var valid = new Order("ABC-1234", 3, "short");
var invalid = new Order("", 0, "a note that is far too long");
var failures = new List<string>();

using HttpResponseMessage optional = await client.PostAsync(new Uri("/optional", UriKind.Relative), null);
if (await optional.Content.ReadAsStringAsync() != "missing")
{
    failures.Add("A missing optional order failed validation.");
}

await Expect("/orders", valid, HttpStatusCode.OK, []);
await Expect("/orders", invalid, HttpStatusCode.BadRequest, ["Sku", "Quantity"]);
await Expect("/filtered", valid, HttpStatusCode.OK, []);
await Expect("/filtered", invalid, HttpStatusCode.UnprocessableEntity, ["Sku", "Quantity"], "Note");
await Expect("/filtered", valid with { Sku = "unknown" }, HttpStatusCode.UnprocessableEntity, ["Sku"]);
await Expect("/manual", invalid, HttpStatusCode.BadRequest, ["Sku", "Quantity"], "Note");

await app.StopAsync();

if (failures.Count != 0)
{
    Console.WriteLine("AOT FAILED: " + string.Join("; ", failures));
    return 1;
}

Console.WriteLine("AOT OK");
return 0;

async Task Expect(string path, Order order, HttpStatusCode status, string[] errors, string? warning = null)
{
    HttpResponseMessage response = await client.PostAsJsonAsync(path, order, SampleJsonContext.Default.Order);
    string body = await response.Content.ReadAsStringAsync();
    Console.WriteLine(path + " " + (int)response.StatusCode + " " + body);

    if (response.StatusCode != status)
    {
        failures.Add(path + " returned " + (int)response.StatusCode);
        return;
    }

    if (errors.Length == 0)
    {
        return;
    }

    using JsonDocument problem = JsonDocument.Parse(body);
    foreach (string error in errors)
    {
        if (!problem.RootElement.GetProperty("errors").TryGetProperty(error, out _))
        {
            failures.Add(path + " has no error at " + error);
        }
    }

    if (warning is not null
        && (!problem.RootElement.TryGetProperty("warnings", out JsonElement warnings) || !warnings.TryGetProperty(warning, out _)))
    {
        failures.Add(path + " has no warning at " + warning);
    }
}

internal sealed record Order(string Sku, int Quantity, string? Note);

internal sealed class Catalog
{
    public string Sku { get; } = "ABC-1234";
}

[Validator(Lifetime = ValidatorLifetime.Scoped)]
internal sealed partial class OrderValidator(Catalog catalog) : Validator<Order>
{
    void Rules(RuleSet<Order> r)
    {
        r.RuleFor(x => x.Sku).NotEmpty().Must(sku => sku == catalog.Sku);
        r.RuleFor(x => x.Quantity).GreaterThan(0);
        r.RuleFor(x => x.Note).MaximumLength(10).WithSeverity(Severity.Warning);
    }
}

[JsonSerializable(typeof(Order))]
internal sealed partial class SampleJsonContext : JsonSerializerContext;
