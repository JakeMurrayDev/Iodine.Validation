using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Iodine.Validation.Generator.Tests.Emitting;

public class CaseEmitterTests
{
    private const string Source = """
        using System.Collections.Generic;
        using System.Runtime.CompilerServices;
        using Iodine.Validation;

        namespace Sample;

        public sealed record Card(string Number);

        public readonly record struct Cash(int Amount);

        public union Payment(Card, Cash);

        [Union]
        public readonly struct Shape : IUnion
        {
            private readonly int _kind;
            private readonly int _size;

            public Shape(Circle circle)
            {
                _kind = 1;
                _size = circle.Radius;
            }

            public Shape(Square square)
            {
                _kind = 2;
                _size = square.Side;
            }

            public object? Value => _kind switch { 1 => new Circle(_size), 2 => new Square(_size), _ => null };

            public bool TryGetValue(out Circle circle)
            {
                circle = new Circle(_size);
                return _kind == 1;
            }

            public bool TryGetValue(out Square square)
            {
                square = new Square(_size);
                return _kind == 2;
            }
        }

        public readonly record struct Circle(int Radius);

        public readonly record struct Square(int Side);

        public abstract record Animal(string Name);

        public record Dog(string Name, int Barks) : Animal(Name);

        public sealed record Puppy(string Name, int Barks, int Weeks) : Dog(Name, Barks);

        public sealed record Cat(string Name, int Lives) : Animal(Name);

        public sealed record Owner(string Name, Payment Payment, Shape? Shape, Animal? Pet, List<Animal> Pets);

        [Validator]
        public sealed partial class CardValidator : Validator<Card>
        {
            static void Rules(RuleSet<Card> r) => r.RuleFor(x => x.Number).Length(4, 4);
        }

        [Validator]
        public sealed partial class AnimalValidator : Validator<Animal>
        {
            static void Rules(RuleSet<Animal> r)
            {
                r.RuleFor(x => x.Name).NotEmpty();
                r.Case<Puppy>(p => p.RuleFor(x => x.Weeks).LessThan(52));
                r.Case<Dog>(d =>
                {
                    d.RuleFor(x => x.Barks).LessThan(10);
                    d.Must(x => x.Barks != 7).WithCode("NotSeven");
                });
                r.Case<Cat>(c => c.RuleSet(Sets.Strict, s => s.RuleFor(x => x.Lives).InclusiveBetween(1, 9)));
            }
        }

        [Validator(StopOnFirstFailure = true)]
        public sealed partial class OwnerValidator : Validator<Owner>
        {
            static void Rules(RuleSet<Owner> r)
            {
                r.RuleFor(x => x.Payment)
                    .Case<Card>(c => c.Include<CardValidator>())
                    .Case<Cash>(c => c.RuleFor(x => x.Amount).GreaterThan(0).WithSeverity(Severity.Warning));
                r.RuleFor(x => x.Shape)
                    .Case<Circle>(c => c.RuleFor(x => x.Radius).GreaterThan(0))
                    .Case<Square>(_ => { });
                r.RuleFor(x => x.Pet)
                    .NotNull()
                    .Case<Dog>(d => d.Case<Puppy>(p => p.RuleFor(x => x.Weeks).LessThan(52)))
                    .Case<Cat>(_ => { })
                    .Must(p => p!.Name.Length < 10).WithCode("ShortName");
                r.RuleForEach(x => x.Pets).Case<Cat>(c => c.RuleFor(x => x.Lives).GreaterThan(0));
                r.RuleFor(x => x.Name).NotEmpty();
            }
        }
        """;

    private const string Probe = """
        public static class Probe
        {
            private static Sample.Owner Good() => new(
                "Ann",
                new Sample.Card("1234"),
                new Sample.Shape(new Sample.Circle(2)),
                new Sample.Dog("Rex", 1),
                [new Sample.Cat("Tom", 9), new Sample.Dog("Fido", 2)]);

            private static string V(Sample.Owner o) => Fmt.R(Sample.OwnerValidator.Instance.Validate(o));

            private static string Ok(Sample.Owner o) => Sample.OwnerValidator.Instance.IsValid(o) ? "true" : "false";

            private static string A(Sample.Animal a, Sample.AnimalValidator.Sets sets = Sample.AnimalValidator.Sets.Default) =>
                Fmt.R(Sample.AnimalValidator.Instance.Validate(a, sets)) + "/" + (Sample.AnimalValidator.Instance.IsValid(a) ? "true" : "false");

            public static string[] Run()
            {
                Sample.Owner good = Good();
                return
                [
                    V(good),
                    Ok(good),
                    V(good with { Payment = new Sample.Card("1") }),
                    V(good with { Payment = new Sample.Cash(-1) }),
                    Ok(good with { Payment = new Sample.Cash(-1) }),
                    V(good with { Payment = default, Shape = null }),
                    V(good with { Shape = new Sample.Shape(new Sample.Circle(0)) }),
                    V(good with { Shape = new Sample.Shape(new Sample.Square(0)) }),
                    V(good with { Pet = null }),
                    V(good with { Pet = new Sample.Puppy("Bo", 1, 60) }),
                    Ok(good with { Pet = new Sample.Puppy("Bo", 1, 60) }),
                    V(good with { Pet = new Sample.Cat("A long cat name", 3) }),
                    V(good with { Pets = [new Sample.Dog("Fido", 2), new Sample.Cat("Tom", 0)] }),
                    V(good with { Pets = [new Sample.Cat("Tom", 0)], Name = "" }),
                    A(new Sample.Puppy("", 99, 60)),
                    A(new Sample.Dog("Rex", 7)),
                    A(new Sample.Dog("Rex", 12)),
                    A(new Sample.Cat("Tom", 12)),
                    A(new Sample.Cat("Tom", 12), Sample.AnimalValidator.Sets.Strict),
                ];
            }

            public static string[] Allocations()
            {
                Sample.Owner good = Good();
                Sample.Animal cat = new Sample.Cat("Tom", 3);
                for (int i = 0; i < 3; i++)
                {
                    Sample.OwnerValidator.Instance.Validate(good);
                    Sample.OwnerValidator.Instance.IsValid(good);
                    Sample.AnimalValidator.Instance.Validate(cat, Sample.AnimalValidator.Sets.Default | Sample.AnimalValidator.Sets.Strict);
                }

                long before = System.GC.GetAllocatedBytesForCurrentThread();
                Sample.OwnerValidator.Instance.Validate(good);
                long validate = System.GC.GetAllocatedBytesForCurrentThread() - before;
                before = System.GC.GetAllocatedBytesForCurrentThread();
                Sample.OwnerValidator.Instance.IsValid(good);
                long isValid = System.GC.GetAllocatedBytesForCurrentThread() - before;
                before = System.GC.GetAllocatedBytesForCurrentThread();
                Sample.AnimalValidator.Instance.Validate(cat, Sample.AnimalValidator.Sets.Default | Sample.AnimalValidator.Sets.Strict);
                long animal = System.GC.GetAllocatedBytesForCurrentThread() - before;
                return [validate.ToString(), isValid.ToString(), animal.ToString()];
            }
        }
        """;

    [Fact]
    public void Case_switches_match_snapshot()
    {
        Snapshot.Match(Drive());
    }

    [Fact]
    public void Case_switches_behave_as_specified()
    {
        EmitterHarness.Run(Compile()).Should().Equal(
            "valid[]",
            "true",
            "invalid[Payment.Number:Length]",
            "valid[Payment.Amount:GreaterThan:Warning]",
            "true",
            "valid[]",
            "invalid[Shape.Radius:GreaterThan]",
            "valid[]",
            "invalid[Pet:NotNull]",
            "invalid[Pet.Weeks:LessThan]",
            "false",
            "invalid[Pet:ShortName]",
            "invalid[Pets[1].Lives:GreaterThan]",
            "invalid[Pets[0].Lives:GreaterThan]",
            "invalid[Name:NotEmpty, Weeks:LessThan]/false",
            "invalid[:NotSeven]/false",
            "invalid[Barks:LessThan]/false",
            "valid[]/true",
            "invalid[Lives:InclusiveBetween]/true");
    }

    [Fact]
    public void Valid_unions_and_hierarchies_allocate_nothing()
    {
        EmitterHarness.Run(Compile(), "Allocations").Should().Equal("0", "0", "0");
    }

    private static CSharpCompilation Compile()
    {
        GeneratorDriver driver = Drive();
        driver.GetRunResult().Diagnostics.Should().BeEmpty();
        CSharpCompilation compilation = EmitterHarness.Compile(
            Source + "\n" + EmitterHarness.Format + "\n" + Probe,
            driver.GetRunResult().GeneratedTrees.Select(t => t.ToString()));
        EmitterHarness.AssertClean(compilation);
        return compilation;
    }

    private static GeneratorDriver Drive() =>
        GeneratorDriverHelper.CreateDriver().RunGenerators(GeneratorDriverHelper.Compile(Source), TestContext.Current.CancellationToken);
}
