namespace Iodine.Validation.Generator.Tests.Fuzzing;

public class CombinationTests
{
    private const string Models = """
        using System.Collections.Generic;
        using System.Threading;
        using System.Threading.Tasks;
        using Iodine.Validation;

        namespace FuzzOut;

        public abstract record Pet(string Name);

        public sealed record Dog(string Name, int Barks) : Pet(Name);

        public sealed record Cat(string Name) : Pet(Name);

        public sealed record Shelter(Pet? Pet, Dictionary<int, string> Prices, Dictionary<int, Pet> Pets);

        public static class Remote
        {
            public static async ValueTask<bool> IsFree(string? value, CancellationToken cancellationToken)
            {
                await Task.Yield();
                return value != "taken";
            }
        }

        """;

    [Fact]
    public void In_parallel_on_map_values_reports_keyed_paths()
    {
        string source = Models + """
            [Validator]
            public sealed partial class ShelterValidator : Validator<Shelter>
            {
                static void Rules(RuleSet<Shelter> r)
                {
                    r.RuleForEachValue(x => x.Prices).MustAsync(Remote.IsFree).WithCode("Taken").InParallel(2);
                }
            }

            public static class Scenarios
            {
                public static Task<ValidationResult> Prices() => ShelterValidator.Instance.ValidateAsync(
                    new Shelter(null, new() { [1] = "a", [7] = "taken", [9] = "b", [12] = "taken" }, new())).AsTask();
            }
            """;

        GeneratedValidator.Scenario(source, "Prices").Should().Equal("Prices[7]:Taken", "Prices[12]:Taken");
    }

    [Fact]
    public void Case_inside_a_parallel_block_awaits_its_async_rules()
    {
        string source = Models + """
            [Validator]
            public sealed partial class ShelterValidator : Validator<Shelter>
            {
                static void Rules(RuleSet<Shelter> r)
                {
                    r.Parallel(p =>
                    {
                        p.RuleFor(x => x.Pet)
                            .Case<Dog>(c => c.RuleFor(x => x.Name).MustAsync(Remote.IsFree).WithCode("Taken"))
                            .Case<Cat>(c => c.RuleFor(x => x.Name).NotEmpty());
                        p.RuleForEachValue(x => x.Prices).MustAsync(Remote.IsFree).WithCode("Taken");
                    });
                }
            }

            public static class Scenarios
            {
                public static Task<ValidationResult> TakenDog() => Run(new Dog("taken", 0));

                public static Task<ValidationResult> UnnamedCat() => Run(new Cat(""));

                public static Task<ValidationResult> FreeDog() => Run(new Dog("rex", 0));

                private static Task<ValidationResult> Run(Pet pet) =>
                    ShelterValidator.Instance.ValidateAsync(new Shelter(pet, new() { [3] = "taken" }, new())).AsTask();
            }
            """;

        GeneratedValidator.Scenario(source, "TakenDog").Should().Equal("Pet.Name:Taken", "Prices[3]:Taken");
        GeneratedValidator.Scenario(source, "UnnamedCat").Should().Equal("Pet.Name:NotEmpty", "Prices[3]:Taken");
        GeneratedValidator.Scenario(source, "FreeDog").Should().Equal("Prices[3]:Taken");
    }

    [Fact]
    public void Case_under_map_values_reports_keyed_paths()
    {
        string source = Models + """
            [Validator]
            public sealed partial class ShelterValidator : Validator<Shelter>
            {
                static void Rules(RuleSet<Shelter> r)
                {
                    r.RuleForEachValue(x => x.Pets)
                        .Case<Dog>(c => c.RuleFor(x => x.Barks).LessThan(3))
                        .Case<Cat>(c => c.RuleFor(x => x.Name).NotEmpty());
                }
            }

            public static class Scenarios
            {
                public static Task<ValidationResult> Pets() => Task.FromResult(ShelterValidator.Instance.Validate(
                    new Shelter(null, new(), new() { [4] = new Dog("rex", 9), [5] = new Cat(""), [6] = new Dog("bo", 1) })));
            }
            """;

        GeneratedValidator.Scenario(source, "Pets").Should().Equal("Pets[4].Barks:LessThan", "Pets[5].Name:NotEmpty");
    }

    [Fact]
    public void Async_case_under_parallel_map_values_reports_keyed_paths()
    {
        string source = Models + """
            [Validator]
            public sealed partial class ShelterValidator : Validator<Shelter>
            {
                static void Rules(RuleSet<Shelter> r)
                {
                    r.RuleForEachValue(x => x.Pets)
                        .Case<Dog>(c => c.RuleFor(x => x.Name).MustAsync(Remote.IsFree).WithCode("Taken"))
                        .InParallel(2);
                }
            }

            public static class Scenarios
            {
                public static Task<ValidationResult> Pets() => ShelterValidator.Instance.ValidateAsync(
                    new Shelter(null, new(), new() { [4] = new Dog("rex", 0), [5] = new Dog("taken", 0), [6] = new Cat("taken"), [8] = new Dog("taken", 0) })).AsTask();
            }
            """;

        GeneratedValidator.Scenario(source, "Pets").Should().Equal("Pets[5].Name:Taken", "Pets[8].Name:Taken");
    }
}
