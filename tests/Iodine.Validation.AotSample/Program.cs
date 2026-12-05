using Iodine.Validation;

var validator = new OrderValidator();
Console.WriteLine("AOT OK: " + validator.GetType().Name);
return 0;

internal sealed record Order(string Sku, int Quantity);

[Validator]
internal sealed partial class OrderValidator : Validator<Order>
{
    static void Rules(RuleSet<Order> r)
    {
    }
}
