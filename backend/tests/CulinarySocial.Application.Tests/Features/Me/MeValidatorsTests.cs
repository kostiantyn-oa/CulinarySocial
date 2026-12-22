using CulinarySocial.Application.Features.Me;
using CulinarySocial.Domain.Users;
using FluentValidation.TestHelper;

namespace CulinarySocial.Application.Tests.Features.Me;

public sealed class MeValidatorsTests
{
    private static UpdateProfileCommand Profile(string userName = "olena", IReadOnlyList<SocialLinkDto>? links = null)
        => new("Олена", userName, "Готую борщі", "Київ", null, links ?? []);

    [Fact]
    public void Profile_Valid() => new UpdateProfileCommandValidator().TestValidate(Profile()).ShouldNotHaveAnyValidationErrors();

    [Fact]
    public void Profile_BadUserName()
        => new UpdateProfileCommandValidator().TestValidate(Profile("ол ена")).ShouldHaveValidationErrorFor(x => x.UserName);

    [Fact]
    public void Profile_BadSocialLink()
        => new UpdateProfileCommandValidator()
            .TestValidate(Profile(links: [new SocialLinkDto(SocialLinkType.Instagram, "instagram.com/olena")]))
            .ShouldHaveValidationErrorFor("SocialLinks[0].Url");

    [Fact]
    public void Password_Weak()
        => new ChangePasswordCommandValidator().TestValidate(new ChangePasswordCommand("old", "short")).ShouldHaveValidationErrorFor(x => x.NewPassword);

    [Fact]
    public void Email_Invalid()
        => new ChangeEmailCommandValidator().TestValidate(new ChangeEmailCommand("not-an-email", "pass")).ShouldHaveValidationErrorFor(x => x.NewEmail);

    [Fact]
    public void Delete_RequiresUserName()
        => new DeleteAccountCommandValidator().TestValidate(new DeleteAccountCommand("", "pass")).ShouldHaveValidationErrorFor(x => x.ConfirmUserName);

    [Fact]
    public void DietProfile_TooManyDisliked()
        => new UpdateDietProfileCommandValidator()
            .TestValidate(new UpdateDietProfileCommand([], [Diet.Vegan], Enumerable.Range(0, 31).Select(_ => Guid.CreateVersion7()).ToList()))
            .ShouldHaveValidationErrorFor(x => x.DislikedIngredientIds);
}
