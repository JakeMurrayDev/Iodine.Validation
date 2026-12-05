namespace Iodine.Validation.Tests.Rules;

public class EnumAndNumberRulesTests
{
    private static bool s_sink;

    public enum Color
    {
        Red = 1,
        Green = 2,
        Blue = 4,
    }

    public enum Tiny : byte
    {
        Zero,
        One,
    }

    [Fact]
    public void IsInEnum_accepts_only_named_values()
    {
        Assert.True(EnumRules.IsInEnum(Color.Red));
        Assert.True(EnumRules.IsInEnum(Color.Blue));
        Assert.True(EnumRules.IsInEnum(Tiny.One));
        Assert.False(EnumRules.IsInEnum((Color)0));
        Assert.False(EnumRules.IsInEnum((Color)3));
        Assert.False(EnumRules.IsInEnum((Tiny)200));
    }

    [Fact]
    public void IsInEnum_passes_null()
    {
        Assert.True(EnumRules.IsInEnum((Color?)null));
        Assert.True(EnumRules.IsInEnum((Color?)Color.Green));
        Assert.False(EnumRules.IsInEnum((Color?)(Color)8));
    }

    [Theory]
    [InlineData("12.34", 4, 2, false, true)]
    [InlineData("123.45", 4, 2, false, false)]
    [InlineData("0.001", 4, 2, false, false)]
    [InlineData("0.05", 2, 2, false, true)]
    [InlineData("99", 4, 2, false, true)]
    [InlineData("100", 4, 2, false, false)]
    [InlineData("-12.34", 4, 2, false, true)]
    [InlineData("0", 1, 0, false, true)]
    [InlineData("1.50", 3, 1, false, false)]
    [InlineData("1.50", 3, 1, true, true)]
    [InlineData("10.00", 2, 0, true, true)]
    [InlineData("79228162514264337593543950335", 29, 0, false, true)]
    [InlineData("79228162514264337593543950335", 28, 0, false, false)]
    public void PrecisionScale_limits_integer_and_fraction_digits(string number, int precision, int scale, bool ignoreTrailingZeros, bool expected) =>
        Assert.Equal(expected, NumberRules.PrecisionScale(decimal.Parse(number, System.Globalization.CultureInfo.InvariantCulture), precision, scale, ignoreTrailingZeros));

    [Fact]
    public void PrecisionScale_passes_null()
    {
        Assert.True(NumberRules.PrecisionScale((decimal?)null, 4, 2, false));
        Assert.False(NumberRules.PrecisionScale((decimal?)123.45m, 4, 2, false));
    }

    [Fact]
    public void Rules_do_not_allocate_on_valid_input()
    {
        Color? color = Color.Green;
        decimal? amount = 12.5m;
        AllocationAssert.NoAllocations(() => s_sink = EnumRules.IsInEnum(Color.Blue));
        AllocationAssert.NoAllocations(() => s_sink = EnumRules.IsInEnum(color));
        AllocationAssert.NoAllocations(() => s_sink = NumberRules.PrecisionScale(12.34m, 4, 2, false));
        AllocationAssert.NoAllocations(() => s_sink = NumberRules.PrecisionScale(amount, 4, 2, true));
    }

    [Fact]
    public void Stubs_bind_to_enum_and_decimal_chains()
    {
        Assert.Equal(typeof(IRuleBuilder<Order, Color>), StubBinding.BoundType(() => StubBinding.Chain<Color>().IsInEnum()));
        Assert.Equal(typeof(IRuleBuilder<Order, Color?>), StubBinding.BoundType(() => StubBinding.Chain<Color?>().IsInEnum()));
        Assert.Equal(typeof(IRuleBuilder<Order, decimal>), StubBinding.BoundType(() => StubBinding.Chain<decimal>().PrecisionScale(4, 2, false)));
        Assert.Equal(typeof(IRuleBuilder<Order, decimal?>), StubBinding.BoundType(() => StubBinding.Chain<decimal?>().PrecisionScale(4, 2, true)));
    }
}
