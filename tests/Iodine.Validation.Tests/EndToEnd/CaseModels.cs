using System.Runtime.CompilerServices;

namespace Iodine.Validation.Tests.EndToEnd;

public sealed record Card(string Number, int Cvv);

public readonly record struct BankTransfer(string Iban);

public readonly record struct Cash(decimal Amount);

public union Payment(Card, BankTransfer, Cash);

public readonly record struct Circle(double Radius);

public readonly record struct Square(double Side);

[Union]
public readonly struct Shape : IUnion
{
    private readonly int _kind;
    private readonly Circle _circle;
    private readonly Square _square;

    public Shape(Circle circle)
    {
        _kind = 1;
        _circle = circle;
    }

    public Shape(Square square)
    {
        _kind = 2;
        _square = square;
    }

    public object? Value => _kind switch
    {
        1 => _circle,
        2 => _square,
        _ => null,
    };

    public bool HasValue => _kind != 0;

    public bool TryGetValue(out Circle circle)
    {
        circle = _circle;
        return _kind == 1;
    }

    public bool TryGetValue(out Square square)
    {
        square = _square;
        return _kind == 2;
    }
}

public abstract record Animal(string Name);

public sealed record Dog(string Name, int Barks) : Animal(Name);

public sealed record Cat(string Name, int Lives) : Animal(Name);

public sealed record Puppy(string Name, int Barks, int AgeInWeeks) : Animal(Name);

public interface IVehicle
{
    int Wheels { get; }
}

public readonly record struct Bike(int Gears) : IVehicle
{
    public int Wheels => 2;
}

public sealed record Checkout(
    string Customer,
    Payment Payment,
    Shape? Shape,
    Animal? Pet,
    List<Animal> Pets,
    IVehicle? Vehicle);

[Validator]
public sealed partial class CardValidator : Validator<Card>
{
    static void Rules(RuleSet<Card> r)
    {
        r.RuleFor(x => x.Number).NotEmpty().Length(16, 16);
        r.RuleFor(x => x.Cvv).InclusiveBetween(100, 999);
    }
}

[Validator]
public sealed partial class PaymentValidator : Validator<Payment>
{
    static void Rules(RuleSet<Payment> r)
    {
        r.Case<Card>(c => c.Include<CardValidator>());
        r.Case<BankTransfer>(b => b.RuleFor(t => t.Iban).NotEmpty().Length(15, 34));
        r.Case<Cash>(_ => { });
    }
}

[Validator]
public sealed partial class AnimalValidator : Validator<Animal>
{
    static void Rules(RuleSet<Animal> r)
    {
        r.RuleFor(x => x.Name).NotEmpty();
        r.Case<Puppy>(p => p.RuleFor(x => x.AgeInWeeks).LessThan(52));
        r.Case<Dog>(d =>
        {
            d.RuleFor(x => x.Barks).LessThan(10);
            d.Must(x => x.Barks != 7).WithCode("NotSeven");
        });
        r.Case<Cat>(c => c.When(x => x.Name != "Garfield", c => c.RuleFor(x => x.Lives).InclusiveBetween(1, 9)));
    }
}

[Validator]
public sealed partial class CheckoutValidator : Validator<Checkout>
{
    static void Rules(RuleSet<Checkout> r)
    {
        r.RuleFor(x => x.Customer).NotEmpty();
        r.RuleFor(x => x.Payment).SetValidator<PaymentValidator>();
        r.RuleFor(x => x.Shape)
            .Case<Circle>(c => c.RuleFor(s => s.Radius).GreaterThan(0.0))
            .Case<Square>(s => s.RuleFor(q => q.Side).GreaterThan(0.0));
        r.RuleFor(x => x.Pet)
            .NotNull()
            .Case<Dog>(d => d.RuleFor(x => x.Barks).LessThan(10))
            .Case<Cat>(c => c.RuleFor(x => x.Lives).InclusiveBetween(1, 9))
            .Must(p => p is null || p.Name.Length < 20).WithCode("ShortName");
        r.RuleForEach(x => x.Pets).Case<Dog>(d => d.RuleFor(x => x.Name).NotEmpty());
        r.RuleFor(x => x.Vehicle).Case<Bike>(b => b.RuleFor(x => x.Gears).GreaterThan(0));
        r.RuleSet(Sets.Strict, r => r.RuleFor(x => x.Payment)
            .Case<Card>(c => c.RuleFor(x => x.Cvv).NotEqual(123))
            .Case<BankTransfer>(_ => { })
            .Case<Cash>(c => c.RuleFor(x => x.Amount).LessThan(1000m)));
    }
}

[Validator]
public sealed partial class ShapeValidator : Validator<Shape>
{
    static void Rules(RuleSet<Shape> r)
    {
        r.Case<Circle>(c => c.RuleFor(x => x.Radius).GreaterThan(0.0));
        r.Case<Square>(s => s.RuleFor(x => x.Side).GreaterThan(0.0).LessThan(100.0));
    }
}
