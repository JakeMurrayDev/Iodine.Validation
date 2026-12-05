using System.Runtime.CompilerServices;
using Microsoft.CodeAnalysis.CSharp;
using static Iodine.Validation.Generator.Tests.Emitting.M;

namespace Iodine.Validation.Generator.Tests.Emitting;

public class ValidatorEmitterTests
{
    internal const string Types = """
        using System.Collections.Generic;
        using Iodine.Validation;

        namespace Sample;

        public interface INamed
        {
            string? Name { get; }
        }

        public sealed record Address(string? City, string? Zip);

        public sealed record Line(string? Sku, int Qty);

        public sealed record Customer : INamed
        {
            public string? Name { get; init; }
            public int Age { get; init; }
            public Address? Address { get; init; }
            public List<Line?>? Lines { get; init; }
            public string[]? Tags { get; init; }
            public IReadOnlyList<int>? Scores { get; init; }
            public IEnumerable<string>? Notes { get; init; }
            public bool IsCompany { get; init; }
            public string? Vat { get; init; }
            public int Start { get; init; }
            public int End { get; init; }
        }

        public sealed partial class AddressValidator : Validator<Address> { }

        public sealed partial class LineValidator : Validator<Line> { }

        public sealed partial class NamedValidator : Validator<INamed> { }

        public sealed partial class CustomerValidator : Validator<Customer> { }
        """;

    private const string CustomerProbe = """
        public static class Probe
        {
            private static readonly Sample.Address GoodAddress = new("Perth", "6000");

            private static Sample.Customer Good() => new()
            {
                Name = "Ann",
                Age = 30,
                Address = GoodAddress,
                Lines = [new Sample.Line("A1", 1), new Sample.Line("B2", 2)],
                Tags = ["a", "bc"],
                Scores = new[] { 1, 2 },
                Notes = null,
                Start = 1,
                End = 2,
            };

            private static string V(Sample.Customer c, Sample.CustomerValidator.Sets sets = Sample.CustomerValidator.Sets.Default) =>
                Fmt.R(Sample.CustomerValidator.Instance.Validate(c, sets));

            private static string Ok(Sample.Customer c) => Sample.CustomerValidator.Instance.IsValid(c) ? "true" : "false";

            public static string[] Run()
            {
                Sample.Customer good = Good();
                return
                [
                    V(good),
                    Ok(good),
                    V(new Sample.Customer { Age = 101, Start = 1, End = 2 }),
                    V(good with { Name = "A" }),
                    Ok(good with { Name = "A" }),
                    V(good with { Name = "Abcdefg" }),
                    V(good with { Address = new Sample.Address("", null) }),
                    V(good with { Lines = [new Sample.Line("", 0), null, new Sample.Line("C", 20)] }),
                    V(good with { Lines = [new Sample.Line("C", 20)] }, Sample.CustomerValidator.Sets.Default | Sample.CustomerValidator.Sets.Create),
                    V(good with { Tags = ["ok", "toolong"], Scores = new[] { 1, -1, -2 }, Notes = ["n", ""] }),
                    V(good with { IsCompany = true, Vat = "", Age = 17 }),
                    V(good with { IsCompany = true, Vat = "abc", Age = 30 }),
                    V(good with { IsCompany = true, Vat = "abc", Age = 17 }),
                    V(good with { Start = 5, End = 1 }),
                    V(good with { Start = 0, End = 20, Age = 3 }),
                    V(good with { Start = 0, End = 20 }),
                    Ok(good with { Start = 0, End = 20 }),
                    Ok(good with { Start = 5, End = 1 }),
                    V(good with { Name = "bad" }),
                    V(good with { Name = "bad" }, Sample.CustomerValidator.Sets.Create),
                    V(good with { Name = "xbad", Age = 0 }, Sample.CustomerValidator.Sets.Create | Sample.CustomerValidator.Sets.Update),
                    V(good with { Name = "xbad" }, Sample.CustomerValidator.Sets.Default | Sample.CustomerValidator.Sets.Update),
                    Ok(good with { Name = "xa", Age = 0 }),
                    Ok(good with { Lines = [new Sample.Line("", 1)] }),
                    Ok(good with { Address = new Sample.Address("Perth", "") }),
                    Ok(good with { Scores = new[] { -1 } }),
                    Ok(good with { IsCompany = true, Vat = "abc" }),
                    Sample.CustomerValidator.Instance.TryValidate(good, out var proof, out var result) && ReferenceEquals(proof.Value, good) && result.IsValid ? "proof" : "no proof",
                    Sample.CustomerValidator.Instance.TryValidate(good with { Age = -1 }, out _, out var failed) ? "proof" : "no proof " + Fmt.R(failed),
                    Fmt.R(((global::Iodine.Validation.IValidator<Sample.Customer>)Sample.CustomerValidator.Instance).Validate(good with { Age = 3 })),
                ];
            }

            public static string[] Allocations()
            {
                Sample.Customer good = Good();
                for (int i = 0; i < 5; i++)
                {
                    Sample.CustomerValidator.Instance.Validate(good);
                    Sample.CustomerValidator.Instance.IsValid(good);
                }

                long before = global::System.GC.GetAllocatedBytesForCurrentThread();
                Sample.CustomerValidator.Instance.Validate(good, Sample.CustomerValidator.Sets.Default | Sample.CustomerValidator.Sets.Create | Sample.CustomerValidator.Sets.Update);
                long validate = global::System.GC.GetAllocatedBytesForCurrentThread() - before;
                before = global::System.GC.GetAllocatedBytesForCurrentThread();
                Sample.CustomerValidator.Instance.IsValid(good);
                long isValid = global::System.GC.GetAllocatedBytesForCurrentThread() - before;
                return [validate.ToString(), isValid.ToString()];
            }
        }
        """;

    internal static ValidatorModel AddressModel() =>
        Validator("Sample", "AddressValidator", "global::Sample.Address",
            Node(Chain("__instance.Zip", "string?", "Zip", Check("string.IsNullOrEmpty(__value)", "ZipRequired", "Zip"))));

    internal static ValidatorModel LineModel() =>
        Validator("Sample", "LineValidator", "global::Sample.Line",
            Node(Chain("__instance.Sku", "string?", "Sku", Check("string.IsNullOrEmpty(__value)", "SkuRequired", "Sku"))),
            Node(Chain("__instance.Qty", "int", "Qty", Check("__value <= 0", "QtyPositive", "Qty"))),
            Set("Create", Node(Chain("__instance.Qty", "int", "Qty", Check("__value > 10", "CreateQtyLimit", "Qty"))))) with
        {
            SetNames = Arr("Create"),
        };

    internal static ValidatorModel NamedModel() =>
        Validator("Sample", "NamedValidator", "global::Sample.INamed",
            Node(Chain("__instance.Name", "string?", "Name", Check("__value == \"bad\"", "NotBad", "Name"))),
            Set("Update", Node(Chain("__instance.Name", "string?", "Name", Check("__value == \"xbad\"", "NotXBad", "Name"))))) with
        {
            SetNames = Arr("Update"),
        };

    internal static ValidatorModel CustomerModel() =>
        Validator("Sample", "CustomerValidator", "global::Sample.Customer",
            Node(Chain("__instance.Name", "string?", "Name",
                Check("__value is null", "NameRequired", "Name"),
                Check("__value.Length < 2", "NameShort", "Name", SeverityKind.Warning),
                Check("__value.Length > 5", "NameLong", "Name")) with { IncludeValue = true }),
            Node(Chain("__instance.Age", "int", "Age",
                Check("__value % 2 != 0", "AgeEven", "Age"),
                Check("__value > 100", "AgeMax", "Age")) with { StopOnFailure = false }),
            Node(Chain("__instance.Address.City", "string?", "Address.City",
                Check("string.IsNullOrEmpty(__value)", "CityRequired", "Address.City")) with { NullGuards = Arr("__instance.Address") }),
            Node(Chain("__instance.Address", "global::Sample.Address?", "Address", ChildCall(Child("global::Sample.AddressValidator")))),
            Node(ForEach("__instance.Lines", "global::System.Collections.Generic.List<global::Sample.Line?>?", CollectionKind.List, "global::Sample.Line?", "Lines",
                Check("__value is null", "LineRequired", "Lines"),
                ChildCall(Child("global::Sample.LineValidator", true, "Create")))),
            Node(ForEach("__instance.Tags", "string[]?", CollectionKind.Array, "string", "Tags",
                Check("__value.Length > 3", "TagLong", "Tags"))),
            Node(ForEach("__instance.Scores", "global::System.Collections.Generic.IReadOnlyList<int>?", CollectionKind.IndexedInterface, "int", "Scores",
                Check("__value < 0", "ScorePositive", "Scores"))),
            Node(ForEach("__instance.Notes", "global::System.Collections.Generic.IEnumerable<string>?", CollectionKind.Enumerable, "string", "Notes",
                Check("__value.Length == 0", "NoteEmpty", "Notes", SeverityKind.Info))),
            When("__instance.IsCompany",
                Node(Chain("__instance.Vat", "string?", "Vat", Check("string.IsNullOrEmpty(__value)", "VatRequired", "Vat"))),
                Object("__instance.Vat is not null && __instance.Vat.ToUpperInvariant() != __instance.Vat", Desc("VatUpper", ""))),
            Node(Chain("__instance.Age", "int", "Age", Check("__value < 18", "AdultCompany", "Age")) with { Condition = "__instance.IsCompany" }),
            Object("__instance.End < __instance.Start", Desc("Range", "")),
            Object("__instance.End - __instance.Start > 10", Desc("WideRange", "", SeverityKind.Warning), evenIfPropertiesInvalid: true, includeValue: false),
            Set("Create", Node(Chain("__instance.Name", "string?", "Name", Check("__value is not null && __value.StartsWith('x')", "NoX", "Name")))),
            Set("Update", Node(Chain("__instance.Age", "int", "Age", Check("__value == 0", "AgeRequired", "Age")))),
            Include(Child("global::Sample.NamedValidator", false, "Update"))) with
        {
            SetNames = Arr("Create", "Update"),
        };

    private const string StructTypes = """
        using Iodine.Validation;

        namespace Other;

        public record struct Point(int X, int Y);

        public sealed record Box(Point Corner, Point? Other);

        public sealed partial class PointValidator : Validator<Point> { }

        public sealed partial class BoxValidator(PointValidator points) : Validator<Box> { }

        public static class Probe
        {
            public static string[] Run()
            {
                var points = new PointValidator();
                var boxes = new BoxValidator(points);
                return
                [
                    Fmt.R(points.Validate(new Point(-1, -1))),
                    Fmt.R(points.Validate(new Point(5, 1))),
                    points.IsValid(new Point(5, 1)) ? "true" : "false",
                    points.IsValid(new Point(1, 5)) ? "true" : "false",
                    Fmt.R(boxes.Validate(new Box(new Point(-1, 0), new Point(3, 1)))),
                    Fmt.R(boxes.Validate(new Box(new Point(1, 2), null))),
                    boxes.IsValid(new Box(new Point(1, 2), new Point(3, 1))) ? "true" : "false",
                    boxes.IsValid(new Box(new Point(1, 2), null)) ? "true" : "false",
                ];
            }
        }
        """;

    internal static ValidatorModel PointModel() =>
        Validator("Other", "PointValidator", "global::Other.Point",
            Node(Chain("__instance.X", "int", "X", Check("__value < 0", "XPositive", "X"))),
            Node(Chain("__instance.Y", "int", "Y", Check("__value < 0", "YPositive", "Y"))),
            Object("__instance.X > __instance.Y", Desc("Ordered", ""), evenIfPropertiesInvalid: true, includeValue: true)) with
        {
            ModelIsReferenceType = false,
            StopOnFirstFailure = true,
        };

    internal static ValidatorModel BoxModel() =>
        Validator("Other", "BoxValidator", "global::Other.Box",
            Node(Chain("__instance.Corner", "global::Other.Point", "Corner", ChildCall(Child("global::Other.PointValidator", false) with { Accessor = "points" }))),
            Node(Chain("__instance.Other", "global::Other.Point?", "Other", ChildCall(Child("global::Other.PointValidator", true) with { Accessor = "points" })))) with
        {
            HasInstance = false,
        };

    [Fact]
    public void Struct_models_injected_children_and_stop_on_first_failure_behave_as_specified()
    {
        CSharpCompilation compilation = EmitterHarness.CompileClean(StructTypes + "\n" + EmitterHarness.Format, PointModel(), BoxModel());

        Assert.Equal(
            [
                "invalid[X:XPositive]",
                "invalid[:Ordered=Point { X = 5, Y = 1 }]",
                "false",
                "true",
                "invalid[Corner.X:XPositive, Other:Ordered=Point { X = 3, Y = 1 }]",
                "valid[]",
                "false",
                "true",
            ],
            EmitterHarness.Run(compilation));
    }

    [Fact]
    public void Stop_on_first_failure_with_struct_model_matches_snapshot()
    {
        MatchSnapshot(EmitterHarness.Emit(PointModel()));
    }

    [Fact]
    public void Returns_null_without_a_model_type()
    {
        Assert.Null(ValidatorEmitter.Emit(Validator("Sample", "X", "global::Sample.M") with { ModelType = null }));
    }

    [Fact]
    public void Customer_validator_compiles_cleanly()
    {
        EmitterHarness.CompileClean(Types + "\n" + EmitterHarness.Format, CustomerModel(), AddressModel(), LineModel(), NamedModel());
    }

    [Fact]
    public void Customer_validator_matches_snapshot()
    {
        MatchSnapshot(EmitterHarness.Emit(CustomerModel()));
    }

    [Fact]
    public void Child_validator_with_rule_sets_matches_snapshot()
    {
        MatchSnapshot(EmitterHarness.Emit(LineModel()));
    }

    [Fact]
    public void Customer_validator_behaves_as_specified()
    {
        CSharpCompilation compilation = EmitterHarness.CompileClean(
            Types + "\n" + EmitterHarness.Format + "\n" + CustomerProbe, CustomerModel(), AddressModel(), LineModel(), NamedModel());

        string[] results = EmitterHarness.Run(compilation);

        Assert.Equal(
            [
                "valid[]",
                "true",
                "invalid[Name:NameRequired, Age:AgeEven, Age:AgeMax]",
                "valid[Name:NameShort:Warning=A]",
                "true",
                "invalid[Name:NameLong=Abcdefg]",
                "invalid[Address.City:CityRequired, Address.Zip:ZipRequired]",
                "invalid[Lines[0].Sku:SkuRequired, Lines[0].Qty:QtyPositive, Lines[1]:LineRequired]",
                "invalid[Lines[0].Qty:CreateQtyLimit]",
                "invalid[Tags[1]:TagLong, Scores[1]:ScorePositive, Scores[2]:ScorePositive, Notes[1]:NoteEmpty:Info]",
                "invalid[Age:AgeEven, Vat:VatRequired, Age:AdultCompany]",
                "invalid[:VatUpper]",
                "invalid[Age:AgeEven, Age:AdultCompany]",
                "invalid[:Range]",
                "invalid[Age:AgeEven, :WideRange:Warning]",
                "valid[:WideRange:Warning]",
                "true",
                "false",
                "invalid[Name:NotBad]",
                "valid[]",
                "invalid[Name:NoX, Age:AgeRequired]",
                "invalid[Name:NotXBad]",
                "true",
                "false",
                "false",
                "false",
                "false",
                "proof",
                "no proof invalid[Age:AgeEven]",
                "invalid[Age:AgeEven]",
            ],
            results);
    }

    [Fact]
    public void Valid_input_allocates_nothing()
    {
        CSharpCompilation compilation = EmitterHarness.CompileClean(
            Types + "\n" + EmitterHarness.Format + "\n" + CustomerProbe, CustomerModel(), AddressModel(), LineModel(), NamedModel());

        Assert.Equal(["0", "0"], EmitterHarness.Run(compilation, "Allocations"));
    }

    private static void MatchSnapshot(string actual, [CallerFilePath] string testFile = "", [CallerMemberName] string testName = "") =>
        Snapshot.Match(actual, testFile, testName);
}
