using Iodine.Validation;

var validator = new OrderValidator();
Validated<Order> validated = validator.SealForSample(new Order("SKU-0001", 2));
Console.WriteLine($"AOT OK: {validated.Value.Sku} x{validated.Value.Quantity}");
return 0;

internal sealed record Order(string Sku, int Quantity);

[Validator]
internal sealed partial class OrderValidator : Validator<Order>
{
    // Temporary until the generator emits Validate/TryValidate.
    public Validated<Order> SealForSample(Order value) => Seal(value);
}
