using Iodine.Validation;

namespace BlazorTests;

public sealed class Line
{
    public string? Sku { get; set; }
}

public sealed class Order
{
    public string? Name { get; set; }

    public string? Email { get; set; }

    public List<Line> Lines { get; set; } = [];

    public int Start { get; set; }

    public int End { get; set; }

    public string? Notes { get; set; }
}

public static class Accounts
{
    [Rule(Message = "{DisplayName} is taken.")]
    public static async ValueTask<bool> NotTaken(string? email, CancellationToken cancellationToken)
    {
        await Task.Yield();
        return email != "taken@example.com";
    }
}

[Validator]
public sealed partial class LineValidator : Validator<Line>
{
    static void Rules(RuleSet<Line> r) => r.RuleFor(x => x.Sku).NotEmpty();
}

[Validator]
public sealed partial class OrderValidator : Validator<Order>
{
    static void Rules(RuleSet<Order> r)
    {
        r.RuleFor(x => x.Name).NotEmpty();
        r.RuleFor(x => x.Name).MaximumLength(20).WithSeverity(Severity.Warning);
        r.RuleFor(x => x.Email).NotTaken();
        r.RuleFor(x => x.Notes).MaximumLength(5);
        r.RuleForEach(x => x.Lines).SetValidator<LineValidator>();
        r.Must(x => x.End >= x.Start).WithMessage("End must not be before start.");
    }
}
