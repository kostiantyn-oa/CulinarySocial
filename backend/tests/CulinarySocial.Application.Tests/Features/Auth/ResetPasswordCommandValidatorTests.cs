using CulinarySocial.Application.Features.Auth.ResetPassword;
using FluentValidation.TestHelper;
using Shouldly;

namespace CulinarySocial.Application.Tests.Features.Auth;

public sealed class ResetPasswordCommandValidatorTests
{
    private readonly ResetPasswordCommandValidator _validator = new();

    [Fact]
    public void Valid_HasNoErrors()
        => _validator.TestValidate(new ResetPasswordCommand("token", "NewPass2026")).ShouldNotHaveAnyValidationErrors();

    [Fact]
    public void EmptyToken_HasError()
        => _validator.TestValidate(new ResetPasswordCommand("", "NewPass2026")).ShouldHaveValidationErrorFor(x => x.Token);

    [Theory]
    [InlineData("short1")]
    [InlineData("noDigitsHere")]
    public void WeakPassword_HasSingleError(string password)
        => _validator.TestValidate(new ResetPasswordCommand("token", password))
            .ShouldHaveValidationErrorFor(x => x.NewPassword)
            .Count().ShouldBe(1);
}
