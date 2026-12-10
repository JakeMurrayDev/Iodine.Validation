using Google.Rpc;
using Grpc.Core;

namespace Iodine.Validation.Grpc.Tests;

public class ShapingTests
{
    [Fact]
    public void Valid_result_has_no_violations()
    {
        ValidationResult result = SignupValidator.Instance.Validate(new Signup { UserName = "ada" });

        result.ToBadRequest().FieldViolations.Should().BeEmpty();
    }

    [Fact]
    public void Only_errors_become_violations()
    {
        ValidationResult result = SignupValidator.Instance.Validate(new Signup { EmailAddress = "much-too-long@example.com" });

        result.Errors.Length.Should().Be(2);
        result.ToBadRequest().FieldViolations.Should().ContainSingle().Which.Field.Should().Be("user_name");
    }

    [Fact]
    public void Status_is_InvalidArgument_and_carries_the_details()
    {
        ValidationResult result = SignupValidator.Instance.Validate(new Signup());

        Google.Rpc.Status status = result.ToRpcStatus("Nope.");

        status.Code.Should().Be((int)Code.InvalidArgument);
        status.Message.Should().Be("Nope.");
        status.GetDetail<BadRequest>().FieldViolations.Should().ContainSingle();
        result.ToRpcException().StatusCode.Should().Be(StatusCode.InvalidArgument);
    }
}
