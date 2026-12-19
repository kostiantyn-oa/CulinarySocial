using CulinarySocial.Application.Features.Auth.Register;
using FluentValidation.TestHelper;

namespace CulinarySocial.Application.Tests.Features.Auth;

public sealed class RegisterCommandValidatorTests
{
    private readonly RegisterCommandValidator _validator = new();

    private static RegisterCommand Valid() => new("olena@example.com", "Borshch2026", "olena_chef", "Олена");

    [Fact]
    public void ValidCommand_HasNoErrors()
        => _validator.TestValidate(Valid()).ShouldNotHaveAnyValidationErrors();

    [Theory]
    [InlineData("short1")]       // < 8 символів
    [InlineData("onlyletters")]  // без цифри
    [InlineData("12345678")]     // без літери
    [InlineData("")]
    public void WeakPassword_HasError(string password)
        => _validator.TestValidate(Valid() with { Password = password }).ShouldHaveValidationErrorFor(x => x.Password);

    [Fact]
    public void CyrillicLettersInPassword_AreLetters()
        => _validator.TestValidate(Valid() with { Password = "борщ2026" }).ShouldNotHaveValidationErrorFor(x => x.Password);

    [Theory]
    [InlineData("not-an-email")]
    [InlineData("")]
    public void InvalidEmail_HasError(string email)
        => _validator.TestValidate(Valid() with { Email = email }).ShouldHaveValidationErrorFor(x => x.Email);

    [Theory]
    [InlineData("ab")]
    [InlineData("олена")]
    [InlineData("admin")]
    public void InvalidOrReservedUserName_HasError(string userName)
        => _validator.TestValidate(Valid() with { UserName = userName }).ShouldHaveValidationErrorFor(x => x.UserName);

    [Fact]
    public void UserNameWithAtAndUppercase_IsNormalizedBeforeCheck()
        => _validator.TestValidate(Valid() with { UserName = "@Olena_Chef" }).ShouldNotHaveValidationErrorFor(x => x.UserName);

    [Fact]
    public void BlankDisplayName_HasError()
        => _validator.TestValidate(Valid() with { DisplayName = "   " }).ShouldHaveValidationErrorFor(x => x.DisplayName);
}
