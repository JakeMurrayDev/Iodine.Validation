using Iodine.Validation;
using Iodine.Validation.Blazor;
using Iodine.Headless.Blazor;
using Microsoft.Extensions.DependencyInjection;

namespace BlazorTests;

public sealed class HeadlessFormTests : IDisposable
{
    private readonly BunitContext _context = new();
    private readonly Line _first = new() { Sku = "A" };
    private readonly Line _second = new() { Sku = "" };
    private readonly Order _order;

    public HeadlessFormTests()
    {
        _context.Services.AddIodineValidators();
        _context.Services.AddIodineHeadlessBlazor();
        _context.JSInterop.Mode = JSRuntimeMode.Loose;
        _context.Renderer.SetRendererInfo(new Microsoft.AspNetCore.Components.RendererInfo("WebAssembly", true));
        _order = new Order { Name = "", Email = "taken@example.com", Lines = [_first, _second], Notes = "far too long" };
    }

    public void Dispose() => _context.Dispose();

    [Fact]
    public async Task Validation_shows_each_error_on_its_field_and_form_level_errors_in_the_summary()
    {
        IRenderedComponent<FormScenario> cut = _context.Render<FormScenario>(p => p.Add(x => x.Model, _order));

        await cut.InvokeAsync(() => cut.Instance.Form!.ValidateAsync());

        cut.WaitForAssertion(() =>
        {
            cut.Find("[data-testid=name-error]").TextContent.Should().Contain("Name");
            cut.FindAll("[data-testid=email-error]").Should().BeEmpty("async rules don't run on input that is already invalid");
            cut.FindAll("[data-testid=sku-error-0]").Should().BeEmpty();
            cut.Find("[data-testid=sku-error-1]").TextContent.Should().Contain("Sku");
            cut.Find("[data-testid=sku-1]").GetAttribute("aria-invalid").Should().Be("true");
            cut.Find("[data-testid=summary]").TextContent.Should().Contain("Notes", "no control is bound to Notes");
        });
    }

    [Fact]
    public async Task Warnings_are_carried_without_making_the_field_invalid()
    {
        _order.Name = "A name that is far too long";
        _order.Email = "ann@example.com";
        _second.Sku = "B";
        _order.Notes = null;
        IRenderedComponent<FormScenario> cut = _context.Render<FormScenario>(p => p.Add(x => x.Model, _order));

        await cut.InvokeAsync(() => cut.Instance.Form!.ValidateAsync());

        cut.WaitForAssertion(() =>
        {
            cut.Find("[data-testid=name-warnings]").TextContent.Should().NotBeEmpty();
            cut.FindAll("[data-testid=name-error]").Should().BeEmpty();
            cut.Find("[data-testid=name]").HasAttribute("aria-invalid").Should().BeFalse();
            cut.FindAll("[data-testid=summary]").Should().BeEmpty();
        });
    }

    [Fact]
    public async Task Fixing_the_model_clears_the_messages()
    {
        IRenderedComponent<FormScenario> cut = _context.Render<FormScenario>(p => p.Add(x => x.Model, _order));
        await cut.InvokeAsync(() => cut.Instance.Form!.ValidateAsync());

        _order.Name = "Ann";
        _order.Email = "ann@example.com";
        _second.Sku = "B";
        _order.Notes = null;
        await cut.InvokeAsync(() => cut.Instance.Form!.ValidateAsync());

        cut.WaitForAssertion(() =>
        {
            cut.Find("[data-testid=name]").HasAttribute("aria-invalid").Should().BeFalse();
            cut.Find("[data-testid=sku-1]").HasAttribute("aria-invalid").Should().BeFalse();
            cut.FindAll("[data-testid=summary]").Should().BeEmpty();
        });
    }

    [Fact]
    public async Task An_async_rule_is_awaited_and_shown_on_its_field()
    {
        _order.Name = "Ann";
        _second.Sku = "B";
        _order.Notes = null;
        IRenderedComponent<FormScenario> cut = _context.Render<FormScenario>(p => p.Add(x => x.Model, _order));

        await cut.InvokeAsync(() => cut.Instance.Form!.ValidateAsync());

        cut.WaitForAssertion(() =>
        {
            cut.Find("[data-testid=email-error]").TextContent.Should().Contain("taken");
            cut.Find("[data-testid=email]").GetAttribute("aria-invalid").Should().Be("true");
        });
    }
}
