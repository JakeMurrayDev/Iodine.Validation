namespace Iodine.Validation.Generator.Tests.Fuzzing;

[Flags]
public enum SingleBitsNoZero
{
    Read = 1,
    Write = 2,
    Delete = 4,
}

[Flags]
public enum MultiBitMembers
{
    None = 0,
    ReadWrite = 3,
    Admin = 4,
}

[Flags]
public enum MixedMembers
{
    Read = 1,
    Write = 2,
    ReadWrite = 3,
    Owner = 12,
}

public sealed record FlagsModel(SingleBitsNoZero Single, MultiBitMembers Multi, MixedMembers Mixed, MixedMembers? Optional);

public class FlagsIsInEnumTests
{
    private const string Source = """
        using Iodine.Validation;
        using Iodine.Validation.Generator.Tests.Fuzzing;

        namespace FuzzOut;

        [Validator]
        public sealed partial class FlagsValidator : Validator<FlagsModel>
        {
            static void Rules(RuleSet<FlagsModel> r)
            {
                r.RuleFor(x => x.Single).IsInEnum();
                r.RuleFor(x => x.Multi).IsInEnum();
                r.RuleFor(x => x.Mixed).IsInEnum();
                r.RuleFor(x => x.Optional).IsInEnum();
            }
        }
        """;

    public static TheoryData<int> Values() => [.. Enumerable.Range(0, 17)];

    [Theory]
    [MemberData(nameof(Values))]
    public void Generated_IsInEnum_accepts_exactly_the_combinations_of_whole_named_flags(int bits)
    {
        var model = new FlagsModel((SingleBitsNoZero)bits, (MultiBitMembers)bits, (MixedMembers)bits, bits == 16 ? null : (MixedMembers)bits);

        ValidationResult result = GeneratedValidator.ValidateOnce(Source, "FlagsValidator", model);

        string[] failing = [.. result.Errors.ToArray().Select(e => e.Path)];
        string[] expected =
        [
            .. FlagsReference.IsInEnum(model.Single) ? [] : new[] { "Single" },
            .. FlagsReference.IsInEnum(model.Multi) ? [] : new[] { "Multi" },
            .. FlagsReference.IsInEnum(model.Mixed) ? [] : new[] { "Mixed" },
            .. model.Optional is not { } optional || FlagsReference.IsInEnum(optional) ? [] : new[] { "Optional" },
        ];
        failing.Should().Equal(expected);
    }

    [Fact]
    public void Zero_passes_only_when_it_is_a_named_value()
    {
        FlagsReference.IsInEnum((SingleBitsNoZero)0).Should().BeFalse();
        FlagsReference.IsInEnum((MultiBitMembers)0).Should().BeTrue();
    }

    [Fact]
    public void Parts_of_a_multi_bit_member_are_not_combinations()
    {
        FlagsReference.IsInEnum((MultiBitMembers)1).Should().BeFalse();
        FlagsReference.IsInEnum((MultiBitMembers)5).Should().BeFalse();
        FlagsReference.IsInEnum(MultiBitMembers.ReadWrite | MultiBitMembers.Admin).Should().BeTrue();
        FlagsReference.IsInEnum((MixedMembers)4).Should().BeFalse();
        FlagsReference.IsInEnum(MixedMembers.Write | MixedMembers.Owner).Should().BeTrue();
    }
}
