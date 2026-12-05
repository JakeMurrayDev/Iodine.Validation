namespace Iodine.Validation.Generator.Tests.Fuzzing;

internal static class Members
{
    public static readonly Member Name = Of("Name", ValueKind.String, static m => m.Name);
    public static readonly Member Alias = Of("Alias", ValueKind.String, static m => m.Alias);
    public static readonly Member InnerCode = Nested("Code", ValueKind.String, static i => i.Code);
    public static readonly Member Count = Of("Count", ValueKind.Int, static m => m.Count);
    public static readonly Member Limit = Of("Limit", ValueKind.Int, static m => m.Limit);
    public static readonly Member InnerLevel = Nested("Level", ValueKind.Int, static i => i.Level);
    public static readonly Member Bonus = Of("Bonus", ValueKind.NullableInt, static m => m.Bonus);
    public static readonly Member Price = Of("Price", ValueKind.Decimal, static m => m.Price);
    public static readonly Member Cost = Of("Cost", ValueKind.Decimal, static m => m.Cost);
    public static readonly Member Start = Of("Start", ValueKind.Date, static m => m.Start);
    public static readonly Member End = Of("End", ValueKind.Date, static m => m.End);
    public static readonly Member Color = Of("Color", ValueKind.Color, static m => m.Color);
    public static readonly Member Inner = Of("Inner", ValueKind.Inner, static m => m.Inner);
    public static readonly Member Items = Of("Items", ValueKind.ItemList, static m => m.Items);
    public static readonly Member Tags = Of("Tags", ValueKind.TagArray, static m => m.Tags);
    public static readonly Member Shade = Of("Shade", ValueKind.NullableColor, static m => m.Shade);
    public static readonly Member Discount = Of("Discount", ValueKind.NullableDecimal, static m => m.Discount);
    public static readonly Member Due = Of("Due", ValueKind.NullableDate, static m => m.Due);
    public static readonly Member Parts = Of("Parts", ValueKind.PartList, static m => m.Parts);
    public static readonly Member Labels = Of("Labels", ValueKind.LabelSequence, static m => m.Labels);
    public static readonly Member Access = Of("Access", ValueKind.Access, static m => m.Access);

    public static readonly Member[] Properties =
        [Name, Alias, InnerCode, Count, Limit, InnerLevel, Bonus, Price, Cost, Start, End, Color, Inner, Items, Tags, Shade, Discount, Due, Parts, Labels, Access];

    public static readonly Member[] Collections = [Items, Tags, Parts, Labels];

    public static readonly Member[] StringSelectors = [Name, Alias, InnerCode];

    public static readonly Member[] IntSelectors = [Count, Limit, InnerLevel];

    public static readonly Member[] DecimalSelectors = [Price, Cost];

    public static readonly Member[] DateSelectors = [Start, End];

    public static Member Own<TModel>(string name, ValueKind kind, Func<TModel, object?> read) =>
        new("x." + name, [name], kind, o => new Reach(true, read((TModel)o)));

    private static Member Of(string name, ValueKind kind, Func<FuzzModel, object?> read) => Own(name, kind, read);

    private static Member Nested(string name, ValueKind kind, Func<FuzzInner, object?> read) =>
        new("x.Inner!." + name, ["Inner", name], kind, o => ((FuzzModel)o).Inner is { } inner ? new Reach(true, read(inner)) : default);
}
