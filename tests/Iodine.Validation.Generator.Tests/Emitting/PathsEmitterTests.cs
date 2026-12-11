using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Iodine.Validation.Generator.Tests.Emitting;

public class PathsEmitterTests
{
    private const string Source = """
        using System.Collections.Generic;
        using Iodine.Validation;

        [assembly: ValidatorDefaults(PathNaming = PathNaming.CamelCase)]

        namespace Sample;

        public sealed record Signal<T>(T Value);

        public sealed record Line(string Sku);

        public sealed record Address(string City);

        public record Pet(string Name);

        public sealed record Dog(string Name, int Barks) : Pet(Name);

        public sealed record SignUp(
            Signal<string> Email,
            string @class,
            string Paths,
            string Email_Value,
            List<Line> Lines,
            Dictionary<string, Line> ByCode,
            Address Home,
            string[] Tags,
            Pet Pet);

        [Validator]
        public sealed partial class LineValidator : Validator<Line>
        {
            static void Rules(RuleSet<Line> r)
            {
                r.RuleFor(x => x.Sku).NotEmpty();
            }
        }

        [Validator]
        public sealed partial class AddressValidator : Validator<Address>
        {
            static void Rules(RuleSet<Address> r)
            {
                r.RuleFor(x => x.City).NotEmpty();
            }
        }

        [Validator]
        public sealed partial class SignUpValidator : Validator<SignUp>
        {
            static void Rules(RuleSet<SignUp> r)
            {
                r.RuleFor(x => x.Email.Value).NotEmpty().WithPath("Email");
                r.RuleFor(x => x.Email.Value).MaximumLength(3).WithPath("Email");
                r.RuleFor(x => x.@class).NotEmpty();
                r.RuleFor(x => x.Paths).NotEmpty();
                r.RuleFor(x => x.Email_Value).NotEmpty();
                r.RuleForEach(x => x.Lines).SetValidator<LineValidator>();
                r.RuleFor(x => x.Lines).MinCount(5);
                r.RuleForEachValue(x => x.ByCode).SetValidator<LineValidator>();
                r.RuleFor(x => x.Home).SetValidator<AddressValidator>();
                r.RuleForEach(x => x.Tags).NotEmpty();
                r.RuleFor(x => x.Pet).Case<Dog>(d => d.RuleFor(x => x.Barks).LessThan(3));
                r.Must(x => x.Tags.Length < 2).WithMessage("Too many tags.");
            }
        }
        """;

    private const string Probe = """
        public static class Probe
        {
            public static string[] Run()
            {
                var bad = new Sample.SignUp(
                    new Sample.Signal<string>(""),
                    "",
                    "",
                    "",
                    new System.Collections.Generic.List<Sample.Line> { new("ok"), new("") },
                    new System.Collections.Generic.Dictionary<string, Sample.Line> { ["x"] = new("") },
                    new Sample.Address(""),
                    new[] { "", "ok" },
                    new Sample.Dog("Rex", 9));
                global::Iodine.Validation.ValidationResult result = Sample.SignUpValidator.Instance.Validate(bad);
                var reported = new System.Collections.Generic.List<string>();
                foreach (global::Iodine.Validation.ValidationError e in result.Errors)
                {
                    reported.Add(e.Path);
                }

                string[] expected =
                [
                    Sample.SignUpValidator.Paths.Email,
                    Sample.SignUpValidator.Paths.@class,
                    Sample.SignUpValidator.Paths.Paths_2,
                    Sample.SignUpValidator.Paths.Email_Value,
                    Sample.SignUpValidator.Paths.LinesAt(1, Sample.LineValidator.Paths.Sku),
                    Sample.SignUpValidator.Paths.Lines,
                    Sample.SignUpValidator.Paths.ByCodeAt("x", Sample.LineValidator.Paths.Sku),
                    Sample.SignUpValidator.Paths.Home + "." + Sample.AddressValidator.Paths.City,
                    Sample.SignUpValidator.Paths.TagsAt(0),
                    Sample.SignUpValidator.Paths.Pet_Barks,
                ];

                return
                [
                    string.Join(" | ", reported),
                    string.Join(" | ", expected),
                    Sample.SignUpValidator.Paths.LinesAt(3),
                    Sample.SignUpValidator.Paths.ByCodeAt(7),
                    result.HasErrors(Sample.SignUpValidator.Paths.Email).ToString(),
                ];
            }
        }
        """;

    [Fact]
    public void Paths_name_every_statically_known_path()
    {
        string[] output = EmitterHarness.Run(Compile());

        output[0].Should().Be(output[1]);
        output[0].Should().Be("Email | class | paths | email_Value | lines[1].sku | lines | byCode[\"x\"].sku | home.city | tags[0] | pet.barks");
        output[2].Should().Be("lines[3]");
        output[3].Should().Be("byCode[7]");
        output[4].Should().Be("True");
    }

    [Fact]
    public void Paths_lists_names_once_and_leaves_out_the_root()
    {
        string paths = GeneratedPaths("SignUpValidator");

        Declarations(paths).Should().Equal(
            "Email",
            "@class",
            "Paths_2",
            "Email_Value",
            "Lines",
            "LinesAt(int index)",
            "LinesAt(int index, string path)",
            "ByCode",
            "ByCodeAt<TKey>(TKey key)",
            "ByCodeAt<TKey>(TKey key, string path)",
            "Home",
            "Tags",
            "TagsAt(int index)",
            "TagsAt(int index, string path)",
            "Pet",
            "Pet_Barks");
    }

    [Fact]
    public void Constant_names_that_collide_get_a_suffix()
    {
        const string source = """
            using Iodine.Validation;

            namespace Sample;

            public sealed record Contact(string Email, string[] Phones, string PhonesAt);

            [Validator]
            public sealed partial class ContactValidator : Validator<Contact>
            {
                static void Rules(RuleSet<Contact> r)
                {
                    r.RuleFor(x => x.Email).NotEmpty();
                    r.RuleFor(x => x.Email).NotEmpty().WithPath("email");
                    r.RuleFor(x => x.PhonesAt).NotEmpty();
                    r.RuleForEach(x => x.Phones).NotEmpty();
                }
            }
            """;

        Declarations(GeneratedPaths("ContactValidator", source)).Should().Equal(
            "Email",
            "Email_2",
            "PhonesAt",
            "Phones",
            "PhonesAt_2(int index)",
            "PhonesAt_2(int index, string path)");
    }

    [Fact]
    public void A_validator_without_member_rules_has_an_empty_Paths()
    {
        const string source = """
            using Iodine.Validation;

            namespace Sample;

            public sealed record Range(int Low, int High);

            [Validator]
            public sealed partial class RangeValidator : Validator<Range>
            {
                static void Rules(RuleSet<Range> r)
                {
                    r.Must(x => x.Low <= x.High).WithMessage("Low must not exceed high.");
                }
            }
            """;

        Declarations(GeneratedPaths("RangeValidator", source)).Should().BeEmpty();
    }

    [Fact]
    public void Members_named_after_keywords_compile_in_fluent_and_annotated_rules()
    {
        const string source = """
            using System.ComponentModel.DataAnnotations;
            using Iodine.Validation;

            namespace Sample;

            public sealed class Ticket
            {
                [Required]
                public string @event { get; init; } = "";

                [Compare(nameof(@event))]
                public string @base { get; init; } = "";

                public string @namespace { get; init; } = "";
            }

            [Validator]
            public sealed partial class TicketValidator : Validator<Ticket>
            {
                static void Rules(RuleSet<Ticket> r)
                {
                    r.IncludeDataAnnotations();
                    r.RuleFor(x => x.@namespace).NotEmpty();
                }
            }

            public static class Probe
            {
                public static string[] Run()
                {
                    global::Iodine.Validation.ValidationResult result = TicketValidator.Instance.Validate(new Ticket { @base = "x" });
                    var reported = new System.Collections.Generic.List<string>();
                    foreach (global::Iodine.Validation.ValidationError e in result.Errors)
                    {
                        reported.Add(e.Path);
                    }

                    return [string.Join(" | ", reported), TicketValidator.Paths.@event + " | " + TicketValidator.Paths.@base + " | " + TicketValidator.Paths.@namespace];
                }
            }
            """;

        GeneratorDriver driver = Drive(source);
        driver.GetRunResult().Diagnostics.Should().BeEmpty();
        CSharpCompilation compilation = EmitterHarness.Compile(source, driver.GetRunResult().GeneratedTrees.Select(t => t.ToString()));
        EmitterHarness.AssertClean(compilation);

        string[] output = EmitterHarness.Run(compilation);
        output[0].Should().Be("event | base | namespace");
        output[1].Should().Be(output[0]);
    }

    private static CSharpCompilation Compile()
    {
        GeneratorDriver driver = Drive(Source);
        driver.GetRunResult().Diagnostics.Should().BeEmpty();
        CSharpCompilation compilation = EmitterHarness.Compile(
            Source + "\n" + Probe,
            driver.GetRunResult().GeneratedTrees.Select(t => t.ToString()));
        EmitterHarness.AssertClean(compilation);
        return compilation;
    }

    private static string GeneratedPaths(string validator, string source = Source)
    {
        GeneratorDriver driver = Drive(source);
        driver.GetRunResult().Diagnostics.Should().BeEmpty();
        string generated = driver.GetRunResult().GeneratedTrees
            .Select(t => t.ToString())
            .Single(t => t.Contains("partial class " + validator, StringComparison.Ordinal));
        EmitterHarness.AssertClean(EmitterHarness.Compile(source, driver.GetRunResult().GeneratedTrees.Select(t => t.ToString())));
        int start = generated.IndexOf("public static class Paths", StringComparison.Ordinal);
        int end = generated.IndexOf("\n    }\n", start, StringComparison.Ordinal);
        return generated.Substring(start, end - start);
    }

    private static string[] Declarations(string paths) =>
    [
        .. paths.Split('\n')
            .Select(line => line.Trim())
            .Where(line => line.StartsWith("public ", StringComparison.Ordinal) && !line.StartsWith("public static class", StringComparison.Ordinal))
            .Select(Declaration),
    ];

    private static string Declaration(string line)
    {
        if (line.StartsWith("public const string ", StringComparison.Ordinal))
        {
            string rest = line.Substring("public const string ".Length);
            return rest.Substring(0, rest.IndexOf(' ', StringComparison.Ordinal));
        }

        string method = line.Substring("public static string ".Length);
        return method.Substring(0, method.IndexOf(')', StringComparison.Ordinal) + 1);
    }

    private static GeneratorDriver Drive(string source) =>
        GeneratorDriverHelper.CreateDriver().RunGenerators(GeneratorDriverHelper.Compile(source), TestContext.Current.CancellationToken);
}
