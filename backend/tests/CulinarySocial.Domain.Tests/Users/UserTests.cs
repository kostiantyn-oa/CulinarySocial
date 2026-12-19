using CulinarySocial.Domain.Common;
using CulinarySocial.Domain.Users;
using Shouldly;

namespace CulinarySocial.Domain.Tests.Users;

public sealed class UserTests
{
    [Fact]
    public void CreateWithPassword_NormalizesEmailAndUserName_AndAddsUserRole()
    {
        var user = User.CreateWithPassword("  Chef@Example.COM ", "@Olena_Chef", " Олена ", "hash");

        user.Email.ShouldBe("chef@example.com");
        user.UserName.ShouldBe("olena_chef");
        user.DisplayName.ShouldBe("Олена");
        user.EmailConfirmed.ShouldBeFalse();
        user.HasPassword.ShouldBeTrue();
        user.Roles.Single().Role.ShouldBe(Role.User);
        user.Roles.Single().UserId.ShouldBe(user.Id);
    }

    [Fact]
    public void CreateFromGoogle_IsConfirmedAndHasNoPassword()
    {
        var user = User.CreateFromGoogle("a@b.com", "olena", "Олена", "google-123");

        user.EmailConfirmed.ShouldBeTrue();
        user.HasPassword.ShouldBeFalse();
        user.GoogleId.ShouldBe("google-123");
    }

    [Fact]
    public void Id_IsGuidVersion7()
    {
        var user = User.CreateWithPassword("a@b.com", "olena", "Олена", "hash");

        user.Id.Version.ShouldBe(7);
    }

    [Fact]
    public void AddRole_IsIdempotent()
    {
        var user = User.CreateWithPassword("a@b.com", "olena", "Олена", "hash");

        user.AddRole(Role.Chef);
        user.AddRole(Role.Chef);

        user.Roles.Count.ShouldBe(2);
        user.HasRole(Role.Chef).ShouldBeTrue();
    }

    [Fact]
    public void RemoveRole_User_Throws()
    {
        var user = User.CreateWithPassword("a@b.com", "olena", "Олена", "hash");

        Should.Throw<DomainException>(() => user.RemoveRole(Role.User));
    }

    [Fact]
    public void UnlinkGoogle_WithoutPassword_Throws()
    {
        var user = User.CreateFromGoogle("a@b.com", "olena", "Олена", "google-123");

        Should.Throw<DomainException>(() => user.UnlinkGoogle());
    }

    [Fact]
    public void LinkGoogle_ConfirmsEmail()
    {
        var user = User.CreateWithPassword("a@b.com", "olena", "Олена", "hash");

        user.LinkGoogle("google-123");

        user.EmailConfirmed.ShouldBeTrue();
        user.GoogleId.ShouldBe("google-123");
    }
}
