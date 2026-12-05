using System.Reflection;
using Microsoft.CodeAnalysis;

namespace Iodine.Validation.Generator.Tests;

public class PipelineModelTests
{
    private static readonly Type[] ForbiddenInModels =
        [typeof(ISymbol), typeof(SyntaxNode), typeof(SyntaxTree), typeof(Compilation), typeof(SemanticModel), typeof(Location)];

    public static TheoryData<Type> ModelTypes() =>
        [.. typeof(ValidatorGenerator).Assembly.GetTypes().Where(t => t.Name.EndsWith("Model", StringComparison.Ordinal))];

    [Fact]
    public void Generator_has_pipeline_models()
    {
        Assert.NotEmpty(ModelTypes());
    }

    [Theory]
    [MemberData(nameof(ModelTypes))]
    public void Model_is_equatable(Type model)
    {
        Assert.True(
            typeof(IEquatable<>).MakeGenericType(model).IsAssignableFrom(model),
            model.Name + " must implement IEquatable<" + model.Name + "> so incremental caching compares by value (ADR 0019).");
    }

    [Theory]
    [MemberData(nameof(ModelTypes))]
    public void Model_holds_no_compilation_objects(Type model)
    {
        IEnumerable<Type> held = model
            .GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            .Select(f => f.FieldType)
            .SelectMany(Flatten);

        Type? forbidden = held.FirstOrDefault(t => ForbiddenInModels.Any(f => f.IsAssignableFrom(t)));

        Assert.True(
            forbidden is null,
            model.Name + " holds " + forbidden?.Name + ", which keeps compilations alive and breaks caching. Copy the data you need into equatable values (ADR 0019).");
    }

    private static IEnumerable<Type> Flatten(Type type) =>
        type.IsGenericType
            ? type.GetGenericArguments().SelectMany(Flatten).Prepend(type)
            : type.IsArray ? Flatten(type.GetElementType()!).Prepend(type) : [type];
}
