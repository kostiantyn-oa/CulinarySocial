using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Features.Recipes.Common;
using CulinarySocial.Domain.Recipes;
using CulinarySocial.Domain.Users;
using Shouldly;

namespace CulinarySocial.Application.Tests.Features.Recipes;

public sealed class RecipeAccessTests
{
    private static readonly Guid Author = Guid.CreateVersion7();

    private sealed class FakeUser(Guid? id, params Role[] roles) : ICurrentUser
    {
        public Guid? UserId => id;
        public bool IsAuthenticated => id is not null;
        public bool IsInRole(Role role) => roles.Contains(role);
    }

    private static readonly FakeUser Guest = new(null);
    private static readonly FakeUser Owner = new(Author, Role.User);
    private static readonly FakeUser Stranger = new(Guid.CreateVersion7(), Role.User);
    private static readonly FakeUser Moderator = new(Guid.CreateVersion7(), Role.User, Role.Moderator);

    [Fact]
    public void Published_VisibleToEveryone()
    {
        RecipeAccess.CanView(RecipeStatus.Published, Author, Guest).ShouldBeTrue();
        RecipeAccess.CanView(RecipeStatus.Published, Author, Stranger).ShouldBeTrue();
    }

    [Fact]
    public void Draft_OnlyOwner()
    {
        RecipeAccess.CanView(RecipeStatus.Draft, Author, Owner).ShouldBeTrue();
        RecipeAccess.CanView(RecipeStatus.Draft, Author, Guest).ShouldBeFalse();
        RecipeAccess.CanView(RecipeStatus.Draft, Author, Stranger).ShouldBeFalse();
        RecipeAccess.CanView(RecipeStatus.Draft, Author, Moderator).ShouldBeFalse(); // чернетка — приватна
    }

    [Fact]
    public void Hidden_OwnerAndModerator()
    {
        RecipeAccess.CanView(RecipeStatus.Hidden, Author, Owner).ShouldBeTrue();
        RecipeAccess.CanView(RecipeStatus.Hidden, Author, Moderator).ShouldBeTrue();
        RecipeAccess.CanView(RecipeStatus.Hidden, Author, Stranger).ShouldBeFalse();
    }
}
