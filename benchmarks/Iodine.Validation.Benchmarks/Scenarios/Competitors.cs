namespace Iodine.Validation.Benchmarks.Scenarios;

public static class Competitors
{
    public static ZaCreateUserValidator ZeroAllocCreateUser { get; } = new();

    public static ZaOrderValidator ZeroAllocOrder { get; } = new(new ZaAddressValidator(), new ZaOrderLineValidator());
}
