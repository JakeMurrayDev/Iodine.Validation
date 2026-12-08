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
        EnumRules.IsInEnum(Color.Red).Should().BeTrue();
        EnumRules.IsInEnum(Color.Blue).Should().BeTrue();
        EnumRules.IsInEnum(Tiny.One).Should().BeTrue();
        EnumRules.IsInEnum((Color)0).Should().BeFalse();
        EnumRules.IsInEnum((Color)3).Should().BeFalse();
        EnumRules.IsInEnum((Tiny)200).Should().BeFalse();
    }

    [Fact]
    public void IsInEnum_passes_null()
    {
        EnumRules.IsInEnum((Color?)null).Should().BeTrue();
        EnumRules.IsInEnum((Color?)Color.Green).Should().BeTrue();
        EnumRules.IsInEnum((Color?)(Color)8).Should().BeFalse();
    }

    [Theory]
    [InlineData("Red", true, true)]
    [InlineData("Blue", true, true)]
    [InlineData("red", true, false)]
    [InlineData("red", false, true)]
    [InlineData("BLUE", false, true)]
    [InlineData("Purple", false, false)]
    [InlineData("1", false, false)]
    [InlineData("-1", false, false)]
    [InlineData("Red,Blue", false, false)]
    [InlineData(" Red", false, false)]
    [InlineData("Red ", false, false)]
    [InlineData("", false, false)]
    public void IsEnumName_accepts_only_names(string value, bool caseSensitive, bool expected)
    {
        EnumRules.IsEnumName<Color>(value, caseSensitive).Should().Be(expected);
        EnumRules.IsEnumName(value, typeof(Color), caseSensitive).Should().Be(expected);
    }

    [Fact]
    public void IsEnumName_is_case_sensitive_by_default_and_passes_null()
    {
        EnumRules.IsEnumName<Color>("Green").Should().BeTrue();
        EnumRules.IsEnumName<Color>("green").Should().BeFalse();
        EnumRules.IsEnumName<Color>(null).Should().BeTrue();
        EnumRules.IsEnumName<Color>(null, caseSensitive: false).Should().BeTrue();
        EnumRules.IsEnumName("Green", typeof(Color)).Should().BeTrue();
        EnumRules.IsEnumName("green", typeof(Color)).Should().BeFalse();
        EnumRules.IsEnumName(null, typeof(Color)).Should().BeTrue();
    }

    [Fact]
    public void IsEnumName_with_a_type_rejects_types_that_are_not_enumerations()
    {
        FluentActions.Invoking(() => EnumRules.IsEnumName("Red", typeof(string))).Should().Throw<ArgumentException>();
        FluentActions.Invoking(() => EnumRules.IsEnumName("Red", null!, caseSensitive: true)).Should().Throw<ArgumentNullException>();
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
        NumberRules.PrecisionScale(decimal.Parse(number, System.Globalization.CultureInfo.InvariantCulture), precision, scale, ignoreTrailingZeros).Should().Be(expected);

    [Fact]
    public void PrecisionScale_passes_null()
    {
        NumberRules.PrecisionScale((decimal?)null, 4, 2, false).Should().BeTrue();
        NumberRules.PrecisionScale((decimal?)123.45m, 4, 2, false).Should().BeFalse();
    }

    [Fact]
    public void Rules_do_not_allocate_on_valid_input()
    {
        Color? color = Color.Green;
        decimal? amount = 12.5m;
        AllocationAssert.NoAllocations(() => s_sink = EnumRules.IsInEnum(Color.Blue));
        AllocationAssert.NoAllocations(() => s_sink = EnumRules.IsInEnum(color));
        AllocationAssert.NoAllocations(() => s_sink = EnumRules.IsEnumName<Color>("Blue"));
        AllocationAssert.NoAllocations(() => s_sink = EnumRules.IsEnumName<Color>("blue", caseSensitive: false));
        AllocationAssert.NoAllocations(() => s_sink = NumberRules.PrecisionScale(12.34m, 4, 2, false));
        AllocationAssert.NoAllocations(() => s_sink = NumberRules.PrecisionScale(amount, 4, 2, true));
    }

    [Fact]
    public void Stubs_bind_to_enum_and_decimal_chains()
    {
        StubBinding.BoundType(() => StubBinding.Chain<Color>().IsInEnum()).Should().Be(typeof(IRuleBuilder<Order, Color>));
        StubBinding.BoundType(() => StubBinding.Chain<Color?>().IsInEnum()).Should().Be(typeof(IRuleBuilder<Order, Color?>));
        StubBinding.BoundType(() => StubBinding.Chain<decimal>().PrecisionScale(4, 2, false)).Should().Be(typeof(IRuleBuilder<Order, decimal>));
        StubBinding.BoundType(() => StubBinding.Chain<decimal?>().PrecisionScale(4, 2, true)).Should().Be(typeof(IRuleBuilder<Order, decimal?>));
    }
}
