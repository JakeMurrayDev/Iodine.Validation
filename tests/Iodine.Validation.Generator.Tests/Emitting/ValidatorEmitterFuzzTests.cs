using System.Text;
using CsCheck;
using static Iodine.Validation.Generator.Tests.Emitting.M;

namespace Iodine.Validation.Generator.Tests.Emitting;

public class ValidatorEmitterFuzzTests
{
    private static readonly Gen<(string Modifiers, string Keyword)> ContainerKind =
        Gen.OneOf(
            ("", "class"),
            ("static", "class"),
            ("sealed", "class"),
            ("abstract", "class"),
            ("", "struct"),
            ("readonly", "struct"),
            ("", "record"),
            ("", "record struct"),
            ("", "interface"));

    private static readonly Gen<Container> Containers =
        Gen.Select(ContainerKind, Gen.Int[0, 2], Gen.OneOf("public", "internal"), (kind, arity, access) => new Container(kind.Modifiers, kind.Keyword, arity, access));

    private static readonly Gen<Features> FeatureSets =
        Gen.Select(Gen.Bool, Gen.Bool, Gen.Bool, Gen.Bool, Gen.Bool, (instance, sets, stop, structModel, cascade) => new Features(instance, sets, stop, structModel, cascade));

    private static readonly Gen<Spec> Specs =
        Gen.Select(
            Gen.Int[0, 3],
            Gen.Int[0, 3].SelectMany(n => Containers.Array[n]),
            Gen.Int[0, 2],
            Gen.OneOf("public", "internal"),
            FeatureSets,
            (namespaceDepth, containers, arity, access, features) => new Spec(namespaceDepth, containers, arity, access, features));

    [Fact]
    public void Emitted_code_compiles_in_any_container_shape()
    {
        Specs.Sample(
            spec => EmitterHarness.CompileClean(spec.Source(), spec.Model(), spec.ItemModel()),
            print: spec => spec.Source());
    }

    private sealed record Container(string Modifiers, string Keyword, int Arity, string Access);

    private sealed record Features(bool HasInstance, bool HasSets, bool StopOnFirstFailure, bool StructModel, bool Continue);

    private sealed record Spec(int NamespaceDepth, Container[] Containers, int Arity, string Access, Features Features)
    {
        private string? Namespace => NamespaceDepth == 0 ? null : string.Join(".", Enumerable.Range(0, NamespaceDepth).Select(i => "Ns" + i));

        private string Global => "global::" + (Namespace is null ? "" : Namespace + ".");

        public string Source()
        {
            var sb = new StringBuilder();
            sb.AppendLine("using Iodine.Validation;");
            if (Namespace is not null)
            {
                sb.Append("namespace ").Append(Namespace).AppendLine(";");
            }

            sb.Append("public ").Append(Features.StructModel ? "record struct" : "sealed record").AppendLine(" Model(int Value, string? Name, int[]? Items, Item? Child);");
            sb.AppendLine("public sealed record Item(int Size);");
            sb.AppendLine("public sealed partial class ItemValidator : Validator<Item> { }");
            for (int i = 0; i < Containers.Length; i++)
            {
                Container c = Containers[i];
                sb.Append(c.Access).Append(' ').Append(c.Modifiers).Append(" partial ").Append(c.Keyword).Append(" Outer").Append(i).Append(TypeParameters("TO" + i + "_", c.Arity)).AppendLine(" {");
            }

            sb.Append(Access).Append(" sealed partial class Checker").Append(TypeParameters("TV", Arity)).AppendLine(" : Validator<Model> { }");
            sb.Append('}', Containers.Length).AppendLine();
            return sb.ToString();
        }

        public ValidatorModel ItemModel() =>
            Validator(Namespace, "ItemValidator", Global + "Item", Node(Chain("__instance.Size", "int", "Size", Check("__value < 0", "SizePositive", "Size"))));

        public ValidatorModel Model()
        {
            TypeDeclarationModel[] chain =
            [
                .. Containers.Select((c, i) => new TypeDeclarationModel(c.Keyword, "Outer" + i + TypeParameters("TO" + i + "_", c.Arity), "Outer" + i)),
                new TypeDeclarationModel("class", "Checker" + TypeParameters("TV", Arity), "Checker"),
            ];

            RuleNodeModel[] nodes =
            [
                Node(Chain("__instance.Name", "string?", "Name",
                    Check("__value is null", "NameRequired", "Name"),
                    Check("__value?.Length > 3", Desc("NameLong", "Name", SeverityKind.Warning, new RuleArgModel("Max", "__arg0"))),
                    Check("__value?.Length > 5", "NameMax", "Name")) with { StopOnFailure = !Features.Continue, IncludeValue = true }),
                Node(ForEach("__instance.Items", "int[]?", CollectionKind.Array, "int", "Items", Check("__value < 0", "ItemPositive", "Items"))),
                Node(Chain("__instance.Child", Global + "Item?", "Child", ChildCall(Child(Global + "ItemValidator")), Check("__value is not null && __value.Size > 10", "ChildSmall", "Child"))),
                When("__instance.Value > 0", Object("__instance.Value > 100", Desc("Small", "")), Node(Chain("__instance.Value", "int", "Value", Check("__value == 7", "NotSeven", "Value")))),
                Object("__instance.Value < 0", Desc("Positive", ""), evenIfPropertiesInvalid: Features.Continue, includeValue: true),
                .. Features.HasSets
                    ? [Set("Create", Node(Chain("__instance.Value", "int", "Value", Check("__value != 0", "Zero", "Value"))), Object("__instance.Value == 1", Desc("NotOne", "")))]
                    : Array.Empty<RuleNodeModel>(),
            ];

            return Validator(Namespace, "Checker", Global + "Model", nodes) with
            {
                TypeChain = Arr(chain),
                ModelIsReferenceType = !Features.StructModel,
                HasInstance = Features.HasInstance,
                StopOnFirstFailure = Features.StopOnFirstFailure,
                SetNames = Features.HasSets ? Arr("Create") : default,
                StaticArgs = Arr(new StaticArgModel("__arg0", "int", "3")),
            };
        }

        private static string TypeParameters(string prefix, int arity) =>
            arity == 0 ? "" : "<" + string.Join(", ", Enumerable.Range(0, arity).Select(i => prefix + i)) + ">";
    }
}
