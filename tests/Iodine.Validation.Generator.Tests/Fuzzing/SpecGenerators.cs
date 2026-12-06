using CsCheck;

namespace Iodine.Validation.Generator.Tests.Fuzzing;

internal static partial class SpecGenerators
{
    private const int MaxDepth = 2;

    private static readonly Gen<Severity> SeverityGen =
        Gen.Frequency<Severity>((4, Gen.Const(Severity.Error)), (1, Gen.Const(Severity.Warning)), (1, Gen.Const(Severity.Info)));

    private static readonly Gen<string?> CodeGen =
        Gen.Frequency<string?>((4, Gen.Const((string?)null)), (1, Gen.Int[0, 3].Select(static n => (string?)("Code" + n))));

    private static readonly Gen<string?> MessageGen =
        Gen.Frequency<string?>((5, Gen.Const((string?)null)), (1, Gen.Const<string?>("{DisplayName} is not acceptable.")));

    private static readonly Gen<Predicate> PredicateGen = Gen.OneOf<Predicate>(
        Gen.Int[-1, 6].Select(static k => new Predicate("x => x.Count > " + k, o => X(o).Count > k)),
        Gen.Const(new Predicate("x => x.Name != null", static o => X(o).Name != null)),
        Gen.Const(new Predicate("x => x.Color == FuzzColor.Green", static o => X(o).Color == FuzzColor.Green)),
        Gen.Const(new Predicate("x => x.Bonus.HasValue", static o => X(o).Bonus.HasValue)),
        Gen.OneOf(-1, 4, 50).Select(static k => new Predicate("x => x.Inner != null && x.Inner.Level > " + k, o => X(o).Inner is { } inner && inner.Level > k)),
        RuleCatalog.DecimalConstant.Select(static d => new Predicate("x => x.Price >= " + ValidatorSpec.Literal(d), o => X(o).Price >= d)),
        Gen.Int[0, 2].Select(static k => new Predicate("x => x.Items != null && x.Items.Count > " + k, o => X(o).Items is { } items && items.Count > k)),
        Gen.Const(new Predicate("x => x.Start < x.End", static o => X(o).Start < X(o).End)),
        Gen.Const(new Predicate("HasBonus", static o => X(o).Bonus.HasValue)),
        Gen.OneOf(0, 10).Select(static k => new Predicate("x => x.Inner == null || x.Inner.Level < " + k, o => X(o).Inner is not { } inner || inner.Level < k)));

    private static readonly Gen<Condition> ConditionGen = Gen.Select(PredicateGen, Gen.Bool, static (p, unless) => new Condition(p, unless));

    private static readonly Gen<Node> ChainGen = Gen.Frequency<Node>(
        (5, Gen.OneOf(Members.Properties).SelectMany(static t => ChainFor(t, forEach: false, t.Kind))),
        (1, Gen.OneOf(Members.Collections).SelectMany(static t => ChainFor(t, forEach: true, t.Kind is ValueKind.ItemList or ValueKind.PartList ? ValueKind.Item : ValueKind.String))));

    private static readonly Gen<Node> ObjectGen = Gen.Select(
        PredicateGen,
        SeverityGen,
        CodeGen,
        MessageGen,
        Chance(5),
        Chance(3),
        static (predicate, severity, code, message, named, even) => (Node)new ObjectNode(predicate, severity, code, message, named ? "Model" : null, even));

    public static readonly Gen<ValidatorSpec> Validator = Gen.Select(
        Chance(4),
        Chance(3),
        Chance(5),
        NodeGen(0, inSet: false).Array[1, 6],
        static (stop, camel, values, nodes) => new ValidatorSpec("FuzzModelValidator", "FuzzModel", stop, camel, values, nodes, Helpers));

    public static readonly Gen<ValidatorSpec> AsyncValidator = Gen.Select(Validator, Gen.Int, Chance(4), static (spec, seed, parallel) => MakeAsync(spec, new Random(seed), parallel));

    private const string Helpers = """
            private static bool IsShort(string? value) => value == null || value.Length < 3;

            private static bool IsEven(int value) => value % 2 == 0;

            private static bool HasBonus(FuzzModel model) => model.Bonus.HasValue;
        """;

    public static readonly Gen<string?> StringValue = Gen.OneOf<string?>(
        null, "", " ", "a", "ab", "abc", "abcdef", "m", "Zed", "zed", "x@y", "@y", "x@", "a@b@c", "http://a.b", "https://ex.com/p", "ftp://x", "12345", "httpZ");

    public static readonly Gen<FuzzModel> Model = Gen.Select(
        BaseModel(),
        PetGen,
        ChoiceGen,
        SlotGen,
        static (model, pet, choice, slot) => model with { Pet = pet, Choice = choice, Slot = slot });

    private static Gen<FuzzModel> BaseModel() => Gen.Select(
        Gen.Select(ItemsGen().Select(static items => items is null ? null! : PartsShape(items)), LabelsGen(), DateGen().Nullable(0.3), Gen.Int[0, 5].Select(static i => (FuzzAccess)i)),
        StringValue,
        StringValue,
        Gen.Int[-3, 12],
        Gen.Int[-3, 12],
        Gen.Int[-3, 12].Nullable(0.3),
        Gen.OneOf(0m, 1m, 1.5m, 1.50m, 10m, 12.345m, 99.99m, -1m, 123456.7m, 0.001m),
        Gen.OneOf(0m, 1.5m, 10m, 99.99m),
        DateGen(),
        DateGen(),
        Gen.Int[-1, 3].Select(static i => (FuzzColor)i),
        Gen.Select(StringValue, Gen.OneOf(-1, 0, 5, 50, 100, 150), static (code, level) => new FuzzInner(code, level)).Null(0.3),
        ItemsGen(),
        TagsGen(),
        Gen.Int[-1, 3].Select(static i => (FuzzColor)i).Nullable(0.3),
        Gen.OneOf(0m, 1.5m, 10m, 12.345m, -1m).Nullable(0.3),
        static (sequences, name, alias, count, limit, bonus, price, cost, start, end, color, inner, items, tags, shade, discount) =>
            new FuzzModel(name, alias, count, limit, bonus, price, cost, start, end, color, inner, items, tags, shade, discount, sequences.Item3, sequences.Item1, sequences.Item2, sequences.Item4));

    private static FuzzModel X(object instance) => (FuzzModel)instance;

    private static Gen<bool> Chance(int oneIn) => Gen.Int[1, oneIn].Select(static i => i == 1);

    private static Gen<Node> ChainFor(Member target, bool forEach, ValueKind kind) => Gen.Select(
        Gen.Frequency<Condition[]>((3, Gen.Const<Condition[]>([])), (1, ConditionGen.Array[1, 2])),
        RuleGen(kind).Array[1, 4],
        Chance(3),
        Chance(5),
        Chance(6),
        (conditions, rules, cont, includeValue, named) => (Node)new ChainNode(
            target,
            forEach,
            [.. conditions],
            rules,
            cont,
            includeValue,
            named ? "Display name" : null));

    private static Gen<ChainRule> RuleGen(ValueKind kind) =>
        RuleCatalog.For(kind).SelectMany(static call => call.Child is not null
            ? Gen.Const(new ChainRule(call, Severity.Error, null, null))
            : Gen.Select(SeverityGen, CodeGen, MessageGen, (severity, code, message) => new ChainRule(call, severity, code, message)));

    private static Gen<Node> NodeGen(int depth, bool inSet)
    {
        var options = new List<(int, IGen<Node>)> { (8, ChainGen), (2, ObjectGen), (1, Gen.Const<Node>(new IncludeNode(ChildValidators.Base))), (2, CaseChainGen) };
        if (depth < MaxDepth)
        {
            options.Add((2, Gen.Select(ConditionGen, NodeGen(depth + 1, inSet).Array[1, 3], static (c, children) => (Node)new BlockNode(c, children))));
            options.Add((inSet ? 1 : 2, Gen.Select(Gen.OneOf("Extra", "Audit"), NodeGen(depth + 1, inSet: true).Array[1, 3], static (name, children) => (Node)new SetNode(name, children))));
        }

        return Gen.Frequency<Node>([.. options]);
    }

    private static Gen<DateOnly> DateGen() => Gen.Frequency<DateOnly>(
        (1, Gen.Const(default(DateOnly))),
        (8, Gen.Int[0, 12].Select(static d => new DateOnly(2025, 12, 26).AddDays(d))));

    private static Gen<List<FuzzItem>> ItemsGen()
    {
        Gen<FuzzItem?> item = Gen.Select(Gen.OneOf<string?>(null, "a", "ab", "abc"), Gen.OneOf(-1, 0, 1, 7, 12), static (name, quantity) => new FuzzItem(name, quantity)).Null(0.15);
        return Gen.Frequency<List<FuzzItem>>(
            (1, Gen.Const((List<FuzzItem>)null!)),
            (6, item.List[0, 3].Select(static list => list.Select(static i => i!).ToList())));
    }

    private static IReadOnlyList<FuzzItem> PartsShape(List<FuzzItem> items) => items.Count % 2 == 0 ? items.AsReadOnly() : [.. items];

    private static Gen<IEnumerable<string>> LabelsGen()
    {
        Gen<string[]> labels = Gen.OneOf("", "a", "ab", "abc", "12").Array[0, 4];
        return Gen.Frequency<IEnumerable<string>>(
            (1, Gen.Const((IEnumerable<string>)null!)),
            (2, labels.Select(static a => (IEnumerable<string>)a)),
            (2, labels.Select(static a => (IEnumerable<string>)new HashSet<string>(a, StringComparer.Ordinal))),
            (2, labels.Select(static a => Lazy(a))));
    }

    private static IEnumerable<string> Lazy(string[] labels)
    {
        foreach (string label in labels)
        {
            yield return label;
        }
    }

    private static Gen<string[]> TagsGen() => Gen.Frequency<string[]>(
        (1, Gen.Const((string[])null!)),
        (6, Gen.OneOf<string?>(null, "", "a", "ab", "abc", "12", "x@y").Array[0, 3].Select(static tags => tags.Select(static t => t!).ToArray())));

    private static ValidatorSpec MakeAsync(ValidatorSpec spec, Random random, bool parallel)
    {
        Node[] nodes = [.. spec.Nodes.Select(n => AddAsync(n, random))];
        if (!ValidatorSpec.HasAsync(nodes))
        {
            nodes = [.. nodes, AsyncChain(Members.Name, random)];
        }

        int first = Array.FindIndex(nodes, static n => n is ChainNode);
        int last = Array.FindLastIndex(nodes, static n => n is ChainNode);
        if (first >= 0 && random.Next(3) == 0)
        {
            int end = first;
            while (end + 1 <= last && nodes[end + 1] is ChainNode)
            {
                end++;
            }

            ChainNode[] grouped = [.. nodes[first..(end + 1)].Cast<ChainNode>()];
            if (grouped.Any(static c => c.IsAsync))
            {
                nodes = [.. nodes[..first], new ParallelNode(grouped), .. nodes[(end + 1)..]];
            }
        }

        return spec with { ClassName = "FuzzAsyncValidator", Nodes = nodes, ParallelExecution = parallel };
    }

    private static Node AddAsync(Node node, Random random) => node switch
    {
        ChainNode chain when random.Next(2) == 0 => WithAsyncRule(chain, random),
        BlockNode block => block with { Children = [.. block.Children.Select(n => AddAsync(n, random))] },
        SetNode set => set with { Children = [.. set.Children.Select(n => AddAsync(n, random))] },
        _ => node,
    };

    private static ChainNode WithAsyncRule(ChainNode chain, Random random)
    {
        List<ChainRule> rules = [.. chain.Rules];
        rules.Insert(random.Next(rules.Count + 1), AsyncRule(random));
        return chain with
        {
            Rules = [.. rules],
            EvenIfInvalid = random.Next(4) == 0,
            MaxDegree = chain.ForEach && random.Next(2) == 0 ? random.Next(1, 4) : 0,
        };
    }

    private static ChainNode AsyncChain(Member target, Random random) =>
        new(target, false, [], [AsyncRule(random)], random.Next(3) == 0, false, null, random.Next(4) == 0);

    private static ChainRule AsyncRule(Random random)
    {
        int salt = random.Next(6);
        string yields = random.Next(2) == 0 ? "true" : "false";
        Severity severity = random.Next(5) switch
        {
            0 => Severity.Warning,
            _ => Severity.Error,
        };

        RuleCall call = random.Next(3) == 0
            ? new RuleCall("MustAsync((x, v, ct) => AsyncChecks.Check(x.Count, " + salt + ", " + yields + ", ct))", "MustAsync", (m, _) => AsyncChecks.Passes(X(m).Count, salt), null, IsAsync: true)
            : new RuleCall("MustAsync((v, ct) => AsyncChecks.Check(v, " + salt + ", " + yields + ", ct))", "MustAsync", (_, v) => AsyncChecks.Passes(v, salt), null, IsAsync: true);
        return new ChainRule(call, severity, random.Next(4) == 0 ? "Remote" : null, null);
    }
}
