using CulinarySocial.Application.Features.Users;
using FluentValidation.TestHelper;

namespace CulinarySocial.Application.Tests.Features.Users;

public sealed class GetFollowListQueryValidatorTests
{
    private readonly GetFollowListQueryValidator _validator = new();

    [Fact]
    public void Defaults_AreValid()
        => _validator.TestValidate(new GetFollowListQuery("olena", FollowDirection.Followers)).ShouldNotHaveAnyValidationErrors();

    [Fact]
    public void PageSizeTooLarge()
        => _validator.TestValidate(new GetFollowListQuery("olena", FollowDirection.Following, 1, 500)).ShouldHaveValidationErrorFor(x => x.PageSize);
}
