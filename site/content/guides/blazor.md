# Blazor

`Iodine.Validation.Blazor` adds a `<Validator>` component that validates a form's model with its Iodine validator and shows each issue next to the input it belongs to.

## Try it

The [playground](/playground) on this site is a Blazor WebAssembly app using this component. Edit the fields and watch the messages update.

## Install

Install the package from [NuGet](https://www.nuget.org/packages/Iodine.Validation.Blazor):

```bash
dotnet add package Iodine.Validation.Blazor --prerelease
```

The package references `Microsoft.AspNetCore.Components.Forms`, not the whole ASP.NET Core framework, so it runs on WebAssembly. It targets .NET 10 and .NET 11 and is AOT-compatible.

Register your validators:

```csharp
builder.Services.AddIodineValidators();
```

Add the namespace to `_Imports.razor`:

```razor
@using Iodine.Validation.Blazor
```

## With `EditForm`

Put `<Validator>` inside an `EditForm` and name the model type with `TModel`, or pass `Model`. The type can't be inferred from the form's model, so a bare `<Validator />` doesn't compile:

```razor
<EditForm Model="order" OnValidSubmit="Save">
    <Validator TModel="Order" />

    <InputText @bind-Value="order.Name" />
    <ValidationMessage For="() => order.Name" />

    <InputText @bind-Value="order.Email" />
    <ValidationMessage For="() => order.Email" />

    @foreach (Line line in order.Lines)
    {
        <InputText @key="line" @bind-Value="line.Sku" />
    }

    <ValidationSummary />
    <button type="submit">Save</button>
</EditForm>

@code {
    private readonly Order order = new();

    private Task Save() => Task.CompletedTask;
}
```

What happens:

- **On submit**, the whole model is validated. On .NET 11, `EditForm` waits for async rules before it decides whether the form is valid.
- **On a field change**, the whole model is validated again, but only that field's messages are updated. Messages for other fields that the validator no longer reports are removed.
- **Each issue finds its input** through the validator's generated path resolver. An issue at `Lines[1].Sku` shows on the input bound to the second line's `Sku`, even inside a loop.
- **Only errors** become messages. Read warnings from `OnValidated`.
- **Issues with no input**, such as object-level rules or members with no bound control, go to `ValidationSummary`.

### Submitting async rules on .NET 10

On .NET 10, `OnValidSubmit` only sees the synchronous verdict. If a check suspends, the form reports validation in progress and skips the valid handler. To save on the first valid attempt, use `OnSubmit` instead and await the validator. Keep the existing inputs inside the form.

```razor
<EditForm Model="order" OnSubmit="SubmitAsync">
    <Validator TModel="Order" @ref="validator" />
    <InputText @bind-Value="order.Email" />
    <ValidationSummary />
    <button type="submit">Save</button>
</EditForm>

@code {
    private readonly Order order = new();
    private Iodine.Validation.Blazor.Validator<Order> validator = default!;

    private async Task SubmitAsync()
    {
        if (await validator.ValidateEditContextAsync())
        {
            await Save();
        }
    }

    private Task Save() => Task.CompletedTask;
}
```

This runs the form's synchronous validators and awaits this component's async rules. On .NET 11 the same method delegates to `EditContext.ValidateAsync()`. Both targets discard stale field results and recheck changes made during submission.

## With an Iodine.Headless.Blazor `Form`

On .NET 11, `<Validator>` also works inside the `Form` component from [Iodine.Headless.Blazor](https://github.com/JakeMurrayDev/Iodine.Headless.Blazor). Pass the model:

```razor
@using Iodine.Headless.Blazor

<Form>
    <Validator Model="order" />

    <FieldRoot>
        <FieldControl @bind-Value="order.Name" />
        <FieldError />
    </FieldRoot>

    <FieldRoot>
        <FieldControl @bind-Value="order.Email" />
        <FieldError />
    </FieldRoot>

    <FormErrorSummary />
</Form>
```

Every pass validates the whole model and returns a complete result to the form. Errors map to error messages. Warnings and info issues map to warnings, which you can show with `FieldValidity`. Issues that don't belong to a field appear in `FormErrorSummary`.

The integration is pinned to Iodine.Headless.Blazor `1.0.0-rc.1` until that package reaches 1.0.

## Parameters

| Parameter | Meaning |
|---|---|
| `Model` | The model to validate. Required in a Headless `Form`; in an `EditForm` it defaults to the form's model. |
| `Validate` | A function that replaces the default validation, for example to run [rule sets](/guides/rule-sets). |
| `OnValidated` | Receives every completed result, warnings included. |

Use `Validate` to choose rule sets:

```razor
<Validator TModel="Customer" Validate="ValidateForUpdate" />

@code {
    [Inject] private CustomerValidator Customers { get; set; } = default!;

    private ValueTask<Iodine.Validation.ValidationResult> ValidateForUpdate(Customer customer, CancellationToken cancellationToken) =>
        new(Customers.Validate(customer, CustomerValidator.Sets.Default | CustomerValidator.Sets.Update));
}
```

Without `Validate`, the component calls `ValidateAsync` on the registered `IAsyncValidator<TModel>`.

## Messages

Messages are formatted in `CultureInfo.CurrentUICulture`, with the `IValidationMessageFormatter` registered in DI if there is one. See [Messages and severity](/guides/messages-and-severity) for localization.

Message formatting is cached per rule, and lookups by path don't allocate, so revalidating on every change stays cheap. The Blazor component maintains its own validation state and message store.

## Things to know

- Inputs must be bound to members of reference types, because Blazor's `FieldIdentifier` needs an object. Issues on struct elements go to the summary.
- The component is named `Validator`, like the core's `Validator<T>` base class. In Razor markup that's not a problem. A C# file that imports both `Iodine.Validation` and `Iodine.Validation.Blazor` must qualify one of them.
- If the component is outside an `EditForm` or `Form`, it throws. It also throws when no validator is registered for the model and you haven't set `Validate`.
- Choose a validator [path naming](/guides/paths) freely; the resolver maps camelCase, JSON and `WithPath` paths back to C# members.

## Related decision records

- [0040: Blazor integration and path resolution](/adr/0040-blazor-integration)
- [0039: Generated paths and WithPath](/adr/0039-generated-paths-and-withpath)
