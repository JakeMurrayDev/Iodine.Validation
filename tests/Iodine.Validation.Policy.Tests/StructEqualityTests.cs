using Microsoft.CodeAnalysis;

namespace Iodine.Validation.Policy.Tests;

/// <summary>
/// Checks that every public structure a consumer can hold compares without boxing (ADR 0036).
/// </summary>
/// <remarks>
/// A UI built on signals compares the old and new value of every memo with <c>EqualityComparer&lt;T&gt;.Default</c>.
/// Without <see cref="IEquatable{T}"/>, that boxes both sides on every change.
/// </remarks>
public class StructEqualityTests
{
    private static readonly Dictionary<string, string> Exempt = new(StringComparer.Ordinal)
    {
        ["Iodine.Validation.ErrorCollector"] = "a mutable buffer that generated validators thread by reference through one validation; nothing holds or compares it",
        ["Iodine.Validation.ParallelJoin"] = "a mutable join of the pending children of one parallel scope inside generated async code; nothing holds or compares it",
        ["Iodine.Validation.ParallelWindow"] = "a mutable window of pending elements of one parallel RuleForEach inside generated async code; nothing holds or compares it",
    };

    [Fact]
    public void Public_structs_implement_IEquatable_and_equality_operators()
    {
        var violations = new Violations();

        foreach (INamedTypeSymbol type in CheckedStructs())
        {
            string name = type.ToDisplayString();

            if (!type.AllInterfaces.Any(i => IsEquatableOf(i, type)))
            {
                violations.Add(name, "implements no IEquatable<" + type.Name + ">, so EqualityComparer<" + type.Name + ">.Default boxes both sides on every comparison. Implement it (ADR 0036), or add the type to the exemptions with the reason nothing compares it.");
            }

            if (!Overrides(type, "Equals", 1) || !Overrides(type, "GetHashCode", 0))
            {
                violations.Add(name, "must override Equals(object) and GetHashCode() to match IEquatable<" + type.Name + "> (ADR 0036).");
            }

            if (!HasOperator(type, "op_Equality") || !HasOperator(type, "op_Inequality"))
            {
                violations.Add(name, "must declare operator == and operator != over two " + type.Name + " values (ADR 0036).");
            }
        }

        violations.AssertNone("Public struct equality");
    }

    [Fact]
    public void Gate_sees_the_result_types()
    {
        string[] names = [.. CheckedStructs().Select(t => t.OriginalDefinition.ToDisplayString())];

        names.Should().Contain(
        [
            "Iodine.Validation.ValidationResult",
            "Iodine.Validation.ValidationResult<T>",
            "Iodine.Validation.ValidationError",
            "Iodine.Validation.Valid",
            "Iodine.Validation.Validated<T>",
            "Iodine.Validation.RuleArg",
        ]);
    }

    [Fact]
    public void Every_exemption_names_a_public_struct()
    {
        var structs = ShippedApi.Types
            .Where(t => t.TypeKind == TypeKind.Struct && ShippedApi.IsVisible(t))
            .Select(t => t.ToDisplayString())
            .ToHashSet(StringComparer.Ordinal);

        Exempt.Keys.Where(name => !structs.Contains(name)).Should().BeEmpty("an exemption for a type that no longer exists hides nothing and should be removed");
    }

    private static IEnumerable<INamedTypeSymbol> CheckedStructs() =>
        ShippedApi.Types.Where(t =>
            t.TypeKind == TypeKind.Struct
            && !t.IsRefLikeType
            && ShippedApi.IsVisible(t)
            && !Exempt.ContainsKey(t.ToDisplayString()));

    private static bool IsEquatableOf(INamedTypeSymbol contract, INamedTypeSymbol type) =>
        contract.OriginalDefinition.ToDisplayString() == "System.IEquatable<T>"
        && SymbolEqualityComparer.Default.Equals(contract.TypeArguments[0], type);

    private static bool Overrides(INamedTypeSymbol type, string name, int parameters) =>
        type.GetMembers(name).OfType<IMethodSymbol>().Any(m => m.IsOverride && m.Parameters.Length == parameters);

    private static bool HasOperator(INamedTypeSymbol type, string name) =>
        type.GetMembers(name).OfType<IMethodSymbol>().Any(m =>
            m.MethodKind == MethodKind.UserDefinedOperator
            && m.Parameters.Length == 2
            && m.Parameters.All(p => SymbolEqualityComparer.Default.Equals(p.Type, type)));
}
