using System.Globalization;
using CsCheck;

namespace Iodine.Validation.Generator.Tests.Fuzzing;

internal static class RuleCatalog
{
    public static readonly Gen<string?> StringConstant = Gen.OneOf<string?>("a", "ab", "abc", "m", "Zed", "x@y");

    public static readonly Gen<string> Fragment = Gen.OneOf("a", "b", "c", "@", "Z", "http");

    public static readonly Gen<int> IntConstant = Gen.Int[-2, 10];

    public static readonly Gen<decimal> DecimalConstant = Gen.OneOf(0m, 1m, 1.5m, 10m, 99.99m, -1m);

    public static readonly Gen<DateOnly> DateConstant = Gen.OneOf(FuzzArgs.Cutoff, FuzzArgs.Later);

    public static readonly Gen<FuzzColor> ColorConstant = Gen.OneOf(FuzzColor.Red, FuzzColor.Green, FuzzColor.Blue);

    public static Gen<RuleCall> For(ValueKind kind) => kind switch
    {
        ValueKind.String => Gen.OneOf<RuleCall>(StringRules().ToArray()),
        ValueKind.Int => Gen.OneOf<RuleCall>(IntRules().ToArray()),
        ValueKind.NullableInt => Gen.OneOf<RuleCall>(NullableIntRules().ToArray()),
        ValueKind.NullableDecimal => Gen.OneOf<RuleCall>(NullableDecimalRules().ToArray()),
        ValueKind.NullableDate => Gen.OneOf<RuleCall>(NullableDateRules().ToArray()),
        ValueKind.NullableColor => Gen.OneOf<RuleCall>(NullableColorRules().ToArray()),
        ValueKind.Access => Gen.OneOf<RuleCall>(AccessRules().ToArray()),
        ValueKind.Decimal => Gen.OneOf<RuleCall>(DecimalRules().ToArray()),
        ValueKind.Date => Gen.OneOf<RuleCall>(DateRules().ToArray()),
        ValueKind.Color => Gen.OneOf<RuleCall>(ColorRules().ToArray()),
        ValueKind.Inner => Gen.OneOf<RuleCall>(InnerRules().ToArray()),
        ValueKind.Item => Gen.OneOf<RuleCall>(ItemRules().ToArray()),
        ValueKind.ItemList => Gen.OneOf<RuleCall>(CollectionRules<FuzzItem>().ToArray()),
        ValueKind.TagArray or ValueKind.LabelSequence => Gen.OneOf<RuleCall>(CollectionRules<string>().ToArray()),
        ValueKind.PartList => Gen.OneOf<RuleCall>(CollectionRules<FuzzItem>().ToArray()),
        _ => throw new ArgumentOutOfRangeException(nameof(kind)),
    };

    public static RuleCall Rule(string call, string code, Func<object, object?, bool> passes) => new(call, code, passes, null);

    public static string Literal(string? text) => text is null ? "null" : ValidatorSpec.Literal(text);

    public static string Literal(int value) => value.ToString(CultureInfo.InvariantCulture);

    public static string Literal(DateOnly value) => value == FuzzArgs.Cutoff ? "FuzzArgs.Cutoff" : "FuzzArgs.Later";

    public static string Literal(FuzzColor value) => "FuzzColor." + value;

    private static FuzzModel X(object instance) => (FuzzModel)instance;

    private static Gen<RuleCall> Const(string call, string code, Func<object, object?, bool> passes) => Gen.Const(Rule(call, code, passes));

    private static IEnumerable<Gen<RuleCall>> StringRules()
    {
        yield return Const("NotNull()", "NotNull", static (_, v) => PresenceRules.NotNull((string?)v));
        yield return Const("Null()", "Null", static (_, v) => PresenceRules.Null((string?)v));
        yield return Const("NotEmpty()", "NotEmpty", static (_, v) => PresenceRules.NotEmpty((string?)v));
        yield return Const("Empty()", "Empty", static (_, v) => PresenceRules.Empty((string?)v));
        yield return Const("EmailAddress()", "EmailAddress", static (_, v) => Iodine.Validation.StringRules.EmailAddress((string?)v));
        yield return Const("Url()", "Url", static (_, v) => Iodine.Validation.StringRules.Url((string?)v));
        yield return Const("Matches(FuzzArgs.Digits)", "Matches", static (_, v) => Iodine.Validation.StringRules.Matches((string?)v, FuzzArgs.Digits));
        yield return Gen.Select(Gen.Int[0, 3], Gen.Int[0, 3], static (min, extra) =>
            Rule("Length(" + min + ", " + (min + extra) + ")", "Length", (_, v) => Iodine.Validation.StringRules.Length((string?)v, min, min + extra)));
        yield return Gen.Int[0, 4].Select(static n => Rule("MinimumLength(" + n + ")", "MinimumLength", (_, v) => Iodine.Validation.StringRules.MinimumLength((string?)v, n)));
        yield return Gen.Int[0, 4].Select(static n => Rule("MaximumLength(" + n + ")", "MaximumLength", (_, v) => Iodine.Validation.StringRules.MaximumLength((string?)v, n)));
        yield return Fragment.Select(static s => Rule("StartsWith(" + Literal(s) + ")", "StartsWith", (_, v) => Iodine.Validation.StringRules.StartsWith((string?)v, s)));
        yield return Fragment.Select(static s => Rule("EndsWith(" + Literal(s) + ")", "EndsWith", (_, v) => Iodine.Validation.StringRules.EndsWith((string?)v, s)));
        yield return Fragment.Select(static s => Rule("Contains(" + Literal(s) + ")", "Contains", (_, v) => Iodine.Validation.StringRules.Contains((string?)v, s)));
        foreach (Gen<RuleCall> rule in Comparisons(StringConstant, Literal, Members.StringSelectors, static v => (string?)v))
        {
            yield return rule;
        }

        foreach (Gen<RuleCall> rule in Sets(StringConstant, Literal, static v => (string?)v))
        {
            yield return rule;
        }

        yield return Gen.Int[0, 4].Select(static k => Rule("Must(v => v == null || v.Length != " + k + ")", "Must", (_, v) => v is not string s || s.Length != k));
        yield return Const("Must((x, v) => v != x.Alias)", "Must", static (m, v) => (string?)v != X(m).Alias);
        yield return Const("Must(IsShort)", "Must", static (_, v) => v is not string s || s.Length < 3);
    }

    private static IEnumerable<Gen<RuleCall>> IntRules()
    {
        foreach (Gen<RuleCall> rule in ValueTypePresence())
        {
            yield return rule;
        }

        yield return Const("NotEmpty()", "NotEmpty", static (_, v) => PresenceRules.NotEmpty((int)v!));
        yield return Const("Empty()", "Empty", static (_, v) => PresenceRules.Empty((int)v!));
        foreach (Gen<RuleCall> rule in Comparisons(IntConstant, Literal, Members.IntSelectors, static v => (int)v!))
        {
            yield return rule;
        }

        foreach (Gen<RuleCall> rule in Sets(IntConstant, Literal, static v => (int)v!))
        {
            yield return rule;
        }

        yield return Gen.Int[2, 4].Select(static k => Rule("Must(v => v % " + k + " != 0)", "Must", (_, v) => (int)v! % k != 0));
        yield return Const("Must((x, v) => v <= x.Limit)", "Must", static (m, v) => (int)v! <= X(m).Limit);
        yield return Const("Must(IsEven)", "Must", static (_, v) => (int)v! % 2 == 0);
    }

    private static IEnumerable<Gen<RuleCall>> NullableIntRules()
    {
        foreach (Gen<RuleCall> rule in Nullable(IntConstant, Literal, [Members.Count], [Members.Bonus]))
        {
            yield return rule;
        }

        foreach (Gen<RuleCall> rule in Sets(IntConstant.Select(static k => (int?)k), static k => Literal(k!.Value), static v => (int?)v))
        {
            yield return rule;
        }

        yield return IntConstant.Select(static k => Rule("Must(v => v != " + k + ")", "Must", (_, v) => (int?)v != k));
        yield return Const("Must((x, v) => v == null || v < x.Limit)", "Must", static (m, v) => (int?)v is not { } n || n < X(m).Limit);
    }

    private static IEnumerable<Gen<RuleCall>> NullableDecimalRules()
    {
        foreach (Gen<RuleCall> rule in Nullable(DecimalConstant, ValidatorSpec.Literal, [Members.Price], [Members.Discount]))
        {
            yield return rule;
        }

        foreach (Gen<RuleCall> rule in Sets(DecimalConstant.Select(static d => (decimal?)d), static d => ValidatorSpec.Literal(d!.Value), static v => (decimal?)v))
        {
            yield return rule;
        }

        yield return Gen.Int[1, 6].SelectMany(static p => Gen.Select(Gen.Int[0, p], Gen.Bool, (s, trailing) =>
            Rule(
                "PrecisionScale(" + p + ", " + s + ", " + (trailing ? "true" : "false") + ")",
                "PrecisionScale",
                (_, v) => NumberRules.PrecisionScale((decimal?)v, p, s, trailing))));
        yield return DecimalConstant.Select(static d => Rule("Must(v => v != " + ValidatorSpec.Literal(d) + ")", "Must", (_, v) => (decimal?)v != d));
    }

    private static IEnumerable<Gen<RuleCall>> NullableDateRules()
    {
        foreach (Gen<RuleCall> rule in Nullable(DateConstant, Literal, [Members.Start], [Members.Due]))
        {
            yield return rule;
        }

        yield return Gen.Int[1, 31].Select(static k => Rule("Must(v => v == null || v.Value.Day != " + k + ")", "Must", (_, v) => (DateOnly?)v is not { } d || d.Day != k));
    }

    private static IEnumerable<Gen<RuleCall>> NullableColorRules()
    {
        yield return Const("NotNull()", "NotNull", static (_, v) => PresenceRules.NotNull((FuzzColor?)v));
        yield return Const("Null()", "Null", static (_, v) => PresenceRules.Null((FuzzColor?)v));
        yield return Const("NotEmpty()", "NotEmpty", static (_, v) => PresenceRules.NotEmpty((FuzzColor?)v));
        yield return Const("Empty()", "Empty", static (_, v) => PresenceRules.Empty((FuzzColor?)v));
        yield return Const("IsInEnum()", "IsInEnum", static (_, v) => EnumRules.IsInEnum((FuzzColor?)v));
        yield return ColorConstant.Select(static c => Rule("Equal(" + Literal(c) + ")", "Equal", (_, v) => ComparisonRules.Equal((FuzzColor?)v, c)));
        yield return ColorConstant.Select(static c => Rule("NotEqual(" + Literal(c) + ")", "NotEqual", (_, v) => ComparisonRules.NotEqual((FuzzColor?)v, c)));
        yield return Const("Equal(x => x.Shade)", "Equal", static (m, v) => ComparisonRules.Equal((FuzzColor?)v, X(m).Shade));
        foreach (Gen<RuleCall> rule in Sets(ColorConstant.Select(static c => (FuzzColor?)c), static c => Literal(c!.Value), static v => (FuzzColor?)v))
        {
            yield return rule;
        }

        yield return ColorConstant.Select(static c => Rule("Must(v => v != " + Literal(c) + ")", "Must", (_, v) => (FuzzColor?)v != c));
    }

    private static IEnumerable<Gen<RuleCall>> Nullable<TValue>(Gen<TValue> constant, Func<TValue, string> literal, Member[] plainSelectors, Member[] liftedSelectors)
        where TValue : struct, IComparable<TValue>
    {
        yield return Const("NotNull()", "NotNull", static (_, v) => PresenceRules.NotNull((TValue?)v));
        yield return Const("Null()", "Null", static (_, v) => PresenceRules.Null((TValue?)v));
        yield return Const("NotEmpty()", "NotEmpty", static (_, v) => PresenceRules.NotEmpty((TValue?)v));
        yield return Const("Empty()", "Empty", static (_, v) => PresenceRules.Empty((TValue?)v));

        (string Name, Func<TValue?, TValue, bool> Plain, Func<TValue?, TValue?, bool> Lifted)[] ordered =
        [
            ("LessThan", static (a, b) => ComparisonRules.LessThan(a, b), static (a, b) => ComparisonRules.LessThan(a, b)),
            ("LessThanOrEqual", static (a, b) => ComparisonRules.LessThanOrEqual(a, b), static (a, b) => ComparisonRules.LessThanOrEqual(a, b)),
            ("GreaterThan", static (a, b) => ComparisonRules.GreaterThan(a, b), static (a, b) => ComparisonRules.GreaterThan(a, b)),
            ("GreaterThanOrEqual", static (a, b) => ComparisonRules.GreaterThanOrEqual(a, b), static (a, b) => ComparisonRules.GreaterThanOrEqual(a, b)),
        ];

        foreach ((string name, Func<TValue?, TValue, bool> plain, Func<TValue?, TValue?, bool> lifted) in ordered)
        {
            yield return constant.Select(k => Rule(name + "(" + literal(k) + ")", name, (_, v) => plain((TValue?)v, k)));
            yield return Gen.OneOf(plainSelectors).Select(s => Rule(name + "(x => " + s.Selector + ")", name, (m, v) => plain((TValue?)v, (TValue)s.Read(m).Value!)));
            yield return Gen.OneOf(liftedSelectors).Select(s => Rule(name + "(x => " + s.Selector + ")", name, (m, v) => lifted((TValue?)v, (TValue?)s.Read(m).Value)));
        }

        yield return constant.Select(k => Rule("Equal(" + literal(k) + ")", "Equal", (_, v) => ComparisonRules.Equal((TValue?)v, k)));
        yield return constant.Select(k => Rule("NotEqual(" + literal(k) + ")", "NotEqual", (_, v) => ComparisonRules.NotEqual((TValue?)v, k)));
        yield return Gen.OneOf(liftedSelectors).Select(static s => Rule("Equal(x => " + s.Selector + ")", "Equal", (m, v) => ComparisonRules.Equal((TValue?)v, (TValue?)s.Read(m).Value)));
        yield return Gen.Select(constant, constant, (a, b) =>
            Rule("InclusiveBetween(" + literal(a) + ", " + literal(b) + ")", "InclusiveBetween", (_, v) => ComparisonRules.InclusiveBetween((TValue?)v, a, b)));
        yield return Gen.Select(constant, constant, (a, b) =>
            Rule("ExclusiveBetween(" + literal(a) + ", " + literal(b) + ")", "ExclusiveBetween", (_, v) => ComparisonRules.ExclusiveBetween((TValue?)v, a, b)));
        yield return Gen.Select(Gen.OneOf(plainSelectors), Gen.OneOf(plainSelectors), static (a, b) => Rule(
            "InclusiveBetween(x => " + a.Selector + ", x => " + b.Selector + ")",
            "InclusiveBetween",
            (m, v) => ComparisonRules.InclusiveBetween((TValue?)v, (TValue)a.Read(m).Value!, (TValue)b.Read(m).Value!)));
    }

    private static IEnumerable<Gen<RuleCall>> DecimalRules()
    {
        foreach (Gen<RuleCall> rule in ValueTypePresence())
        {
            yield return rule;
        }

        yield return Const("NotEmpty()", "NotEmpty", static (_, v) => PresenceRules.NotEmpty((decimal)v!));
        yield return Const("Empty()", "Empty", static (_, v) => PresenceRules.Empty((decimal)v!));
        foreach (Gen<RuleCall> rule in Comparisons(DecimalConstant, ValidatorSpec.Literal, Members.DecimalSelectors, static v => (decimal)v!))
        {
            yield return rule;
        }

        foreach (Gen<RuleCall> rule in Sets(DecimalConstant, ValidatorSpec.Literal, static v => (decimal)v!))
        {
            yield return rule;
        }

        yield return Gen.Int[1, 6].SelectMany(static p => Gen.Select(Gen.Int[0, p], Gen.Bool, (s, trailing) =>
            Rule(
                "PrecisionScale(" + p + ", " + s + ", " + (trailing ? "true" : "false") + ")",
                "PrecisionScale",
                (_, v) => NumberRules.PrecisionScale((decimal)v!, p, s, trailing))));
        yield return DecimalConstant.Select(static d => Rule("Must(v => v != " + ValidatorSpec.Literal(d) + ")", "Must", (_, v) => (decimal)v! != d));
        yield return Const("Must((x, v) => v >= x.Cost)", "Must", static (m, v) => (decimal)v! >= X(m).Cost);
    }

    private static IEnumerable<Gen<RuleCall>> DateRules()
    {
        foreach (Gen<RuleCall> rule in ValueTypePresence())
        {
            yield return rule;
        }

        yield return Const("NotEmpty()", "NotEmpty", static (_, v) => PresenceRules.NotEmpty((DateOnly)v!));
        yield return Const("Empty()", "Empty", static (_, v) => PresenceRules.Empty((DateOnly)v!));
        foreach (Gen<RuleCall> rule in Comparisons(DateConstant, Literal, Members.DateSelectors, static v => (DateOnly)v!))
        {
            yield return rule;
        }

        yield return Gen.Int[1, 31].Select(static k => Rule("Must(v => v.Day != " + k + ")", "Must", (_, v) => ((DateOnly)v!).Day != k));
        yield return Const("Must((x, v) => v <= x.End)", "Must", static (m, v) => (DateOnly)v! <= X(m).End);
    }

    private static IEnumerable<Gen<RuleCall>> ColorRules()
    {
        foreach (Gen<RuleCall> rule in ValueTypePresence())
        {
            yield return rule;
        }

        yield return Const("IsInEnum()", "IsInEnum", static (_, v) => EnumRules.IsInEnum((FuzzColor)v!));
        yield return Const("NotEmpty()", "NotEmpty", static (_, v) => PresenceRules.NotEmpty((FuzzColor)v!));
        yield return Const("Empty()", "Empty", static (_, v) => PresenceRules.Empty((FuzzColor)v!));
        yield return ColorConstant.Select(static c => Rule("Equal(" + Literal(c) + ")", "Equal", (_, v) => ComparisonRules.Equal((FuzzColor)v!, c)));
        yield return ColorConstant.Select(static c => Rule("NotEqual(" + Literal(c) + ")", "NotEqual", (_, v) => ComparisonRules.NotEqual((FuzzColor)v!, c)));
        foreach (Gen<RuleCall> rule in Sets(ColorConstant, Literal, static v => (FuzzColor)v!))
        {
            yield return rule;
        }

        yield return ColorConstant.Select(static c => Rule("Must(v => v != " + Literal(c) + ")", "Must", (_, v) => (FuzzColor)v! != c));
    }

    private static IEnumerable<Gen<RuleCall>> AccessRules()
    {
        if (!KnownIssues.FlagsIsInEnumDisagreesWithRuleMethod)
        {
            yield return Const("IsInEnum()", "IsInEnum", static (_, v) => EnumRules.IsInEnum((FuzzAccess)v!));
        }

        yield return Const("NotEmpty()", "NotEmpty", static (_, v) => PresenceRules.NotEmpty((FuzzAccess)v!));
        yield return Const("Empty()", "Empty", static (_, v) => PresenceRules.Empty((FuzzAccess)v!));
        yield return Const("Equal(FuzzAccess.Read)", "Equal", static (_, v) => ComparisonRules.Equal((FuzzAccess)v!, FuzzAccess.Read));
        yield return Const("In(FuzzAccess.Read, FuzzAccess.Write)", "In", static (_, v) => SetRules.In((FuzzAccess)v!, FuzzAccess.Read, FuzzAccess.Write));
        yield return Const("Must(v => (v & FuzzAccess.Write) == 0)", "Must", static (_, v) => ((FuzzAccess)v! & FuzzAccess.Write) == 0);
    }

    private static IEnumerable<Gen<RuleCall>> InnerRules()
    {
        yield return Const("NotNull()", "NotNull", static (_, v) => PresenceRules.NotNull((FuzzInner?)v));
        yield return Const("Null()", "Null", static (_, v) => PresenceRules.Null((FuzzInner?)v));
        yield return Gen.Const(new RuleCall("SetValidator<FuzzInnerValidator>()", "", null, ChildValidators.Inner));
        yield return Gen.OneOf(0, 5, 100).Select(static k => Rule("Must(v => v == null || v.Level != " + k + ")", "Must", (_, v) => v is not FuzzInner i || i.Level != k));
        yield return IntConstant.Select(static k => Rule("Must((x, v) => v != null || x.Count > " + k + ")", "Must", (m, v) => v is not null || X(m).Count > k));
    }

    private static IEnumerable<Gen<RuleCall>> ItemRules()
    {
        yield return Const("NotNull()", "NotNull", static (_, v) => PresenceRules.NotNull((FuzzItem?)v));
        yield return Const("Null()", "Null", static (_, v) => PresenceRules.Null((FuzzItem?)v));
        yield return Gen.Const(new RuleCall("SetValidator<FuzzItemValidator>()", "", null, ChildValidators.Item));
        yield return Gen.OneOf(0, 1, 7).Select(static k => Rule("Must(v => v == null || v.Quantity != " + k + ")", "Must", (_, v) => v is not FuzzItem i || i.Quantity != k));
    }

    private static IEnumerable<Gen<RuleCall>> CollectionRules<TElement>()
    {
        yield return Const("NotNull()", "NotNull", static (_, v) => PresenceRules.NotNull((IEnumerable<TElement>?)v));
        yield return Const("Null()", "Null", static (_, v) => PresenceRules.Null((IEnumerable<TElement>?)v));
        yield return Const("NotEmpty()", "NotEmpty", static (_, v) => PresenceRules.NotEmpty((IEnumerable<TElement>?)v));
        yield return Const("Empty()", "Empty", static (_, v) => PresenceRules.Empty((IEnumerable<TElement>?)v));
        yield return Const("Unique()", "Unique", static (_, v) => Iodine.Validation.CollectionRules.Unique((IEnumerable<TElement>?)v));
        yield return Gen.Int[0, 3].Select(static k => Rule("MinCount(" + k + ")", "MinCount", (_, v) => Iodine.Validation.CollectionRules.MinCount((IEnumerable<TElement>?)v, k)));
        yield return Gen.Int[0, 3].Select(static k => Rule("MaxCount(" + k + ")", "MaxCount", (_, v) => Iodine.Validation.CollectionRules.MaxCount((IEnumerable<TElement>?)v, k)));
        yield return Gen.Select(Gen.Int[0, 2], Gen.Int[0, 2], static (min, extra) =>
            Rule("Count(" + min + ", " + (min + extra) + ")", "Count", (_, v) => Iodine.Validation.CollectionRules.Count((IEnumerable<TElement>?)v, min, min + extra)));
        yield return Gen.Int[0, 3].Select(static k => Rule("Must(v => v == null || v.Count() != " + k + ")", "Must", (_, v) => v is not IEnumerable<TElement> e || e.Count() != k));
    }

    private static IEnumerable<Gen<RuleCall>> ValueTypePresence()
    {
        yield return Const("NotNull()", "NotNull", static (_, v) => PresenceRules.NotNull(v));
        yield return Const("Null()", "Null", static (_, v) => PresenceRules.Null(v));
    }

    private static IEnumerable<Gen<RuleCall>> Comparisons<TValue>(Gen<TValue> constant, Func<TValue, string> literal, Member[] selectors, Func<object?, TValue> cast)
        where TValue : IComparable<TValue>?
    {
        (string Name, Func<TValue, TValue, bool> Check)[] operators =
        [
            ("Equal", ComparisonRules.Equal),
            ("NotEqual", ComparisonRules.NotEqual),
            ("LessThan", ComparisonRules.LessThan),
            ("LessThanOrEqual", ComparisonRules.LessThanOrEqual),
            ("GreaterThan", ComparisonRules.GreaterThan),
            ("GreaterThanOrEqual", ComparisonRules.GreaterThanOrEqual),
        ];

        foreach ((string name, Func<TValue, TValue, bool> check) in operators)
        {
            yield return constant.Select(k => Rule(name + "(" + literal(k) + ")", name, (_, v) => check(cast(v), k)));
            yield return Gen.OneOf(selectors).Select(s => Rule(
                name + "(x => " + s.Selector + ")",
                name,
                (m, v) => s.Read(m) is not { Reached: true } other || check(cast(v), cast(other.Value))));
        }

        (string Name, Func<TValue, TValue, TValue, bool> Check)[] ranges =
        [
            ("InclusiveBetween", ComparisonRules.InclusiveBetween),
            ("ExclusiveBetween", ComparisonRules.ExclusiveBetween),
        ];

        foreach ((string name, Func<TValue, TValue, TValue, bool> check) in ranges)
        {
            yield return Gen.Select(constant, constant, (a, b) => Rule(name + "(" + literal(a) + ", " + literal(b) + ")", name, (_, v) => check(cast(v), a, b)));
            yield return Gen.Select(Gen.OneOf(selectors), Gen.OneOf(selectors), (a, b) => Rule(
                name + "(x => " + a.Selector + ", x => " + b.Selector + ")",
                name,
                (m, v) => a.Read(m) is not { Reached: true } from || b.Read(m) is not { Reached: true } to || check(cast(v), cast(from.Value), cast(to.Value))));
        }
    }

    private static IEnumerable<Gen<RuleCall>> Sets<TValue>(Gen<TValue> constant, Func<TValue, string> literal, Func<object?, TValue> cast)
    {
        yield return constant.Array[1, 3].Select(ks => Rule("In(" + string.Join(", ", ks.Select(literal)) + ")", "In", (_, v) => SetRules.In(cast(v), ks)));
        yield return constant.Array[1, 3].Select(ks => Rule("NotIn(" + string.Join(", ", ks.Select(literal)) + ")", "NotIn", (_, v) => SetRules.NotIn(cast(v), ks)));
    }
}
