using System.Text;
using CsCheck;
using Iodine.Validation.Generator.Tests.Fuzzing;
using Microsoft.CodeAnalysis;

namespace Iodine.Validation.Generator.Tests;

public class GeneratorFuzzTests
{
    private const int DefaultValidatorIterations = 40;

    private const int InstancesPerValidator = 40;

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

    private static readonly Gen<ContainerSpec> Container =
        Gen.Select(ContainerKind, Gen.Int[0, 2], Gen.OneOf("public", "internal"), (kind, arity, access) => new ContainerSpec(kind.Modifiers, kind.Keyword, arity, access));

    private static readonly Gen<DeclarationSpec> Declaration =
        Gen.Select(
            Gen.Int[0, 3],
            Gen.Int[0, 3].SelectMany(n => Container.Array[n]),
            Gen.Int[0, 2],
            Gen.OneOf("public", "internal"),
            (namespaceDepth, containers, validatorArity, access) => new DeclarationSpec(namespaceDepth, containers, validatorArity, access));

    [Fact]
    public void Any_valid_validator_declaration_generates_code_that_compiles()
    {
        Declaration.Sample(
            spec =>
            {
                string source = spec.ToSource();
                Compilation input = GeneratorDriverHelper.Compile(source);
                Errors(input.GetDiagnostics()).Should().BeEmpty();

                GeneratorDriver driver = GeneratorDriverHelper.CreateDriver()
                    .RunGeneratorsAndUpdateCompilation(input, out Compilation output, out _);

                GeneratorRunResult run = driver.GetRunResult().Results.Single();
                run.Exception.Should().BeNull();
                run.GeneratedSources.Should().ContainSingle(s => s.HintName != "IodineValidators.DependencyInjection.g.cs");
                Errors(output.GetDiagnostics()).Should().BeEmpty();
            },
            print: spec => spec.ToSource());
    }

    [Fact]
    public void Generated_validators_agree_with_the_reference_interpreter()
    {
        Gen.Select(SpecGenerators.Validator, SpecGenerators.Model.Array[InstancesPerValidator]).Sample(
            (spec, models) =>
            {
                using GeneratedValidator validator = GeneratedValidator.Load(GeneratedValidator.Source(spec));
                foreach (FuzzModel model in models)
                {
                    Differential.AssertAgrees(spec, validator, model);
                }
            },
            iter: Environment.GetEnvironmentVariable("CsCheck_Iter") is null ? DefaultValidatorIterations : Check.Iter,
            print: sample => GeneratedValidator.Source(sample.Item1));
    }

    [Fact]
    public void Generated_async_validators_agree_with_the_reference_interpreter()
    {
        Gen.Select(SpecGenerators.AsyncValidator, SpecGenerators.Model.Array[InstancesPerValidator]).Sample(
            (spec, models) =>
            {
                using GeneratedValidator validator = GeneratedValidator.Load(GeneratedValidator.Source(spec));
                foreach (FuzzModel model in models)
                {
                    Differential.AssertAgrees(spec, validator, model);
                }
            },
            iter: Environment.GetEnvironmentVariable("CsCheck_Iter") is null ? DefaultValidatorIterations : Check.Iter,
            print: sample => GeneratedValidator.Source(sample.Item1));
    }

    private static IEnumerable<string> Errors(IEnumerable<Diagnostic> diagnostics) =>
        diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error).Select(d => d.ToString());

    private sealed record ContainerSpec(string Modifiers, string Keyword, int Arity, string Access);

    private sealed record DeclarationSpec(int NamespaceDepth, ContainerSpec[] Containers, int ValidatorArity, string Access)
    {
        public string ToSource()
        {
            var sb = new StringBuilder();
            sb.AppendLine("using Iodine.Validation;");
            if (NamespaceDepth > 0)
            {
                sb.Append("namespace ").Append(string.Join(".", Enumerable.Range(0, NamespaceDepth).Select(i => "Ns" + i))).AppendLine(";");
            }

            sb.AppendLine("public sealed record Model(int Value);");

            for (int i = 0; i < Containers.Length; i++)
            {
                ContainerSpec c = Containers[i];
                sb.Append(c.Access).Append(' ').Append(c.Modifiers).Append(" partial ").Append(c.Keyword).Append(" Outer").Append(i).Append(TypeParameters("TO" + i + "_", c.Arity)).AppendLine(" {");
            }

            sb.AppendLine("[Validator]");
            sb.Append(Access).Append(" sealed partial class Checker").Append(TypeParameters("TV", ValidatorArity))
                .AppendLine(" : Validator<Model> { static void Rules(RuleSet<Model> r) { } }");

            sb.Append('}', Containers.Length).AppendLine();
            return sb.ToString();
        }

        private static string TypeParameters(string prefix, int arity) =>
            arity == 0 ? "" : "<" + string.Join(", ", Enumerable.Range(0, arity).Select(i => prefix + i)) + ">";
    }
}
