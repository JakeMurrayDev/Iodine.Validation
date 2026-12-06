using CsCheck;

namespace Iodine.Validation.Generator.Tests.Fuzzing;

internal static partial class SpecGenerators
{
    private const int MaxCaseDepth = 2;

    private static readonly int[][] Orders = [[0, 1, 2], [0, 2, 1], [1, 0, 2], [1, 2, 0], [2, 0, 1], [2, 1, 0]];

    private static Gen<Node> CaseChainGen => Gen.Frequency<Node>((2, PetChain()), (1, UnionChain(PetCaseMembers.Choice, static v => ((FuzzChoice)v!).Value)), (1, UnionChain(PetCaseMembers.Slot, static v => ((FuzzSlot)v!).Value)));

    private static Gen<FuzzPet?> PetGen => Gen.Frequency<FuzzPet?>(
        (1, Gen.Const((FuzzPet?)null)),
        (2, Gen.Select(Gen.OneOf<string?>(null, "a", "Rex"), Gen.Int[-1, 12], static (name, barks) => (FuzzPet?)new FuzzDog(name, barks))),
        (2, Gen.Select(Gen.OneOf<string?>(null, "a", "Bo"), Gen.Int[-1, 12], Gen.Int[0, 60], static (name, barks, weeks) => (FuzzPet?)new FuzzPuppy(name, barks, weeks))),
        (2, Gen.Select(Gen.OneOf<string?>(null, "a", "Tom"), Gen.Int[-1, 12], static (name, lives) => (FuzzPet?)new FuzzCat(name, lives))));

    private static Gen<FuzzChoice> ChoiceGen => Gen.Frequency<FuzzChoice>(
        (1, Gen.Const(default(FuzzChoice))),
        (2, CaseItem.Select(static i => new FuzzChoice(i))),
        (2, CaseInner.Select(static i => new FuzzChoice(i))),
        (2, Gen.Int[-2, 10].Select(static n => new FuzzChoice(n))));

    private static Gen<FuzzSlot?> SlotGen => Gen.Frequency<FuzzSlot?>(
        (1, Gen.Const((FuzzSlot?)null)),
        (1, Gen.Const<FuzzSlot?>(default(FuzzSlot))),
        (2, CaseItem.Select(static i => (FuzzSlot?)new FuzzSlot(i))),
        (2, CaseInner.Select(static i => (FuzzSlot?)new FuzzSlot(i))),
        (2, Gen.Int[-2, 10].Select(static n => (FuzzSlot?)new FuzzSlot(n))));

    private static Gen<FuzzItem> CaseItem => Gen.Select(Gen.OneOf<string?>(null, "a", "ab", "abc"), Gen.OneOf(-1, 0, 1, 7, 12), static (name, quantity) => new FuzzItem(name, quantity));

    private static Gen<FuzzInner> CaseInner => Gen.Select(StringValue, Gen.OneOf(-1, 0, 5, 50, 100, 150), static (code, level) => new FuzzInner(code, level));

    private static Gen<Node> PetChain() => Gen.Select(
        Gen.Frequency<Condition[]>((3, Gen.Const<Condition[]>([])), (1, ConditionGen.Array[1, 2])),
        Chance(3),
        Gen.Int[1, 7].SelectMany(static mask => Branches([CaseTypes.Puppy, CaseTypes.Dog, CaseTypes.Cat], mask, [0, 1, 2])),
        Chance(3),
        Gen.Select(Chance(4), Chance(5), Chance(6)),
        static (conditions, notNull, branches, must, options) =>
        {
            var rules = new List<ChainRule>();
            if (notNull)
            {
                rules.Add(new ChainRule(RuleCatalog.Rule("NotNull()", "NotNull", static (_, v) => v is not null), Severity.Error, null, null));
            }

            rules.Add(new ChainRule(new RuleCall("", "", null, null, new CaseSwitch(static v => v, branches)), Severity.Error, null, null));
            if (must)
            {
                rules.Add(new ChainRule(RuleCatalog.Rule("Must(v => v == null || v.Name != \"a\")", "Must", static (_, v) => v is not FuzzPet p || p.Name != "a"), Severity.Error, null, null));
            }

            return (Node)new ChainNode(PetCaseMembers.Pet, ForEach: false, conditions, [.. rules], options.Item1, options.Item2, options.Item3 ? "Display name" : null);
        });

    private static Gen<Node> UnionChain(Member target, Func<object?, object?> subject) => Gen.Select(
        Gen.Frequency<Condition[]>((3, Gen.Const<Condition[]>([])), (1, ConditionGen.Array[1, 2])),
        Gen.Int[0, 5].SelectMany(static order => Branches([CaseTypes.Item, CaseTypes.Inner, CaseTypes.Number], 7, Orders[order])),
        Chance(4),
        (conditions, branches, cont) => (Node)new ChainNode(
            target,
            ForEach: false,
            conditions,
            [new ChainRule(new RuleCall("", "", null, null, new CaseSwitch(subject, branches)), Severity.Error, null, null)],
            cont,
            IncludeValue: false,
            WithName: null));

    private static Gen<CaseBranch[]> Branches(CaseType[] types, int mask, int[] order)
    {
        CaseType[] chosen = [.. order.Where(i => (mask & (1 << i)) != 0).Select(i => types[i])];
        Gen<CaseBranch>[] branches = [.. chosen.Select(static t => Body(t, 0).Select(children => new CaseBranch(t.Type, children)))];
        return branches.Length switch
        {
            1 => branches[0].Select(static a => new[] { a }),
            2 => Gen.Select(branches[0], branches[1], static (a, b) => new[] { a, b }),
            _ => Gen.Select(branches[0], branches[1], branches[2], static (a, b, c) => new[] { a, b, c }),
        };
    }

    private static Gen<Node[]> Body(CaseType type, int depth) =>
        Gen.Frequency<Node[]>((1, Gen.Const(Array.Empty<Node>())), (3, BodyNode(type, depth).Array[1, 3].Select(OneSwitch)));

    private static Node[] OneSwitch(Node[] nodes)
    {
        bool seen = false;
        return [.. nodes.Where(n => n is not CaseNode || !seen && (seen = true))];
    }

    private static Gen<Node> BodyNode(CaseType type, int depth)
    {
        var options = new List<(int, IGen<Node>)> { (2, BodyObject(type)) };
        if (type.Members.Length != 0)
        {
            options.Add((4, Gen.OneOf(type.Members).SelectMany(m => BodyChain(type, m))));
        }

        if (depth < MaxCaseDepth)
        {
            options.Add((1, Gen.Select(CaseCondition(type), BodyNode(type, depth + 1).Array[1, 2].Select(OneSwitch), static (c, children) => (Node)new BlockNode(c, children))));
        }

        if (type == CaseTypes.Dog && depth < MaxCaseDepth)
        {
            options.Add((1, Body(CaseTypes.Puppy, depth + 1).Select(static children => (Node)new CaseNode(new CaseSwitch(static v => v, [new CaseBranch(typeof(FuzzPuppy), children)])))));
        }

        return Gen.Frequency<Node>([.. options]);
    }

    private static Gen<Node> BodyChain(CaseType type, Member member) => Gen.Select(
        Gen.Frequency<Condition[]>((3, Gen.Const<Condition[]>([])), (1, CaseCondition(type).Array[1, 2])),
        SafeRule(member.Kind).Array[1, 3],
        Chance(3),
        Chance(5),
        Chance(6),
        (conditions, rules, cont, includeValue, named) => (Node)new ChainNode(member, ForEach: false, conditions, rules, cont, includeValue, named ? "Display name" : null));

    private static Gen<Node> BodyObject(CaseType type) => Gen.Select(
        type.Predicate,
        SeverityGen,
        CodeGen,
        MessageGen,
        Chance(5),
        Chance(3),
        static (predicate, severity, code, message, named, even) => (Node)new ObjectNode(predicate, severity, code, message, named ? "Model" : null, even));

    private static Gen<Condition> CaseCondition(CaseType type) => Gen.Select(type.Predicate, Gen.Bool, static (p, unless) => new Condition(p, unless));

    private static Gen<ChainRule> SafeRule(ValueKind kind) =>
        RuleCatalog.For(kind)
            .Where(static call => !call.Call.Contains("x =>", StringComparison.Ordinal) && !call.Call.Contains("(x,", StringComparison.Ordinal))
            .SelectMany(static call => Gen.Select(SeverityGen, CodeGen, MessageGen, (severity, code, message) => new ChainRule(call, severity, code, message)));

    private sealed record CaseType(Type Type, Member[] Members, Gen<Predicate> Predicate);

    private static class CaseTypes
    {
        public static readonly CaseType Item = new(
            typeof(FuzzItem),
            [Members.Own<FuzzItem>("Name", ValueKind.String, static i => i.Name), Members.Own<FuzzItem>("Quantity", ValueKind.Int, static i => i.Quantity)],
            Gen.OneOf<Predicate>(
                Gen.Int[-1, 8].Select(static k => new Predicate("x => x.Quantity > " + k, o => ((FuzzItem)o).Quantity > k)),
                Gen.Const(new Predicate("x => x.Name != null", static o => ((FuzzItem)o).Name != null))));

        public static readonly CaseType Inner = new(
            typeof(FuzzInner),
            [Members.Own<FuzzInner>("Code", ValueKind.String, static i => i.Code), Members.Own<FuzzInner>("Level", ValueKind.Int, static i => i.Level)],
            Gen.OneOf<Predicate>(
                Gen.OneOf(-1, 0, 5, 50, 100).Select(static k => new Predicate("x => x.Level > " + k, o => ((FuzzInner)o).Level > k)),
                Gen.Const(new Predicate("x => x.Code != null", static o => ((FuzzInner)o).Code != null))));

        public static readonly CaseType Number = new(
            typeof(int),
            [],
            Gen.OneOf<Predicate>(
                Gen.Int[-2, 10].Select(static k => new Predicate("x => x > " + k, o => (int)o > k)),
                Gen.Const(new Predicate("x => x % 2 == 0", static o => (int)o % 2 == 0))));

        public static readonly CaseType Dog = new(
            typeof(FuzzDog),
            [Members.Own<FuzzDog>("Name", ValueKind.String, static d => d.Name), Members.Own<FuzzDog>("Barks", ValueKind.Int, static d => d.Barks)],
            Gen.OneOf<Predicate>(
                Gen.Int[-1, 10].Select(static k => new Predicate("x => x.Barks > " + k, o => ((FuzzDog)o).Barks > k)),
                Gen.Const(new Predicate("x => x.Name != null", static o => ((FuzzDog)o).Name != null))));

        public static readonly CaseType Puppy = new(
            typeof(FuzzPuppy),
            [Members.Own<FuzzPuppy>("Barks", ValueKind.Int, static d => d.Barks), Members.Own<FuzzPuppy>("Weeks", ValueKind.Int, static d => d.Weeks)],
            Gen.Int[0, 52].Select(static k => new Predicate("x => x.Weeks > " + k, o => ((FuzzPuppy)o).Weeks > k)));

        public static readonly CaseType Cat = new(
            typeof(FuzzCat),
            [Members.Own<FuzzCat>("Name", ValueKind.String, static c => c.Name), Members.Own<FuzzCat>("Lives", ValueKind.Int, static c => c.Lives)],
            Gen.OneOf<Predicate>(
                Gen.Int[-1, 9].Select(static k => new Predicate("x => x.Lives > " + k, o => ((FuzzCat)o).Lives > k)),
                Gen.Const(new Predicate("x => x.Name != null", static o => ((FuzzCat)o).Name != null))));
    }

    private static class PetCaseMembers
    {
        public static readonly Member Pet = Members.Own<FuzzModel>("Pet", ValueKind.Pet, static m => m.Pet);

        public static readonly Member Choice = Members.Own<FuzzModel>("Choice", ValueKind.Choice, static m => m.Choice);

        public static readonly Member Slot = Members.Own<FuzzModel>("Slot", ValueKind.Slot, static m => m.Slot);
    }
}
