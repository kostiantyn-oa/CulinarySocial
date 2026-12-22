using CulinarySocial.Domain.Common;
using CulinarySocial.Domain.Users;
using Shouldly;

namespace CulinarySocial.Domain.Tests.Users;

public sealed class UserProfileTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 20, 10, 0, 0, TimeSpan.Zero);

    private static User NewUser() => User.CreateWithPassword("a@b.com", "olena", "Олена", "hash");

    [Fact]
    public void UpdateProfile_TrimsAndEmptyBecomesNull()
    {
        var user = NewUser();
        user.UpdateProfile("  Олена К. ", "  ", " Львів ");

        user.DisplayName.ShouldBe("Олена К.");
        user.Bio.ShouldBeNull();
        user.City.ShouldBe("Львів");
    }

    [Fact]
    public void UpdateProfile_EmptyName_Throws()
        => Should.Throw<DomainException>(() => NewUser().UpdateProfile(" ", null, null));

    [Fact]
    public void SetSocialLinks_OnePerType_UpdatesInPlace()
    {
        var user = NewUser();
        user.SetSocialLinks([(SocialLinkType.Instagram, "https://instagram.com/olena"), (SocialLinkType.Website, "https://olena.ua")]);
        var instagram = user.SocialLinks.Single(l => l.Type == SocialLinkType.Instagram);

        user.SetSocialLinks([(SocialLinkType.Instagram, "https://instagram.com/olena.chef"), (SocialLinkType.Website, "  ")]);

        user.SocialLinks.Count.ShouldBe(1);
        user.SocialLinks.Single().ShouldBeSameAs(instagram); // рядок оновлено, а не перестворено
        instagram.Url.ShouldBe("https://instagram.com/olena.chef");
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("instagram.com/olena")]
    [InlineData("ftp://olena.ua")]
    public void SetSocialLinks_InvalidUrl_Throws(string url)
        => Should.Throw<DomainException>(() => NewUser().SetSocialLinks([(SocialLinkType.Website, url)]));

    [Fact]
    public void SetSocialLinks_DuplicateType_Throws()
        => Should.Throw<DomainException>(() => NewUser().SetSocialLinks(
            [(SocialLinkType.Website, "https://a.ua"), (SocialLinkType.Website, "https://b.ua")]));

    [Fact]
    public void SetDietProfile_SyncsSets()
    {
        var user = NewUser();
        var milk = Guid.CreateVersion7();
        var nuts = Guid.CreateVersion7();
        var onion = Guid.CreateVersion7();

        user.SetDietProfile([milk, nuts, milk], [Diet.Vegetarian], [onion]);
        user.Allergens.Count.ShouldBe(2);
        user.Diets.Single().Diet.ShouldBe(Diet.Vegetarian);

        user.SetDietProfile([nuts], [], []);
        user.Allergens.Single().AllergenId.ShouldBe(nuts);
        user.Diets.ShouldBeEmpty();
        user.DislikedIngredients.ShouldBeEmpty();
    }

    [Fact]
    public void ChangeEmail_ResetsConfirmation_OnlyWhenChanged()
    {
        var user = User.CreateFromGoogle("a@b.com", "olena", "Олена", "g");
        user.ChangeEmail(" A@B.com ");
        user.EmailConfirmed.ShouldBeTrue();

        user.ChangeEmail("new@b.com");
        user.Email.ShouldBe("new@b.com");
        user.EmailConfirmed.ShouldBeFalse();
    }

    [Fact]
    public void Deactivate_ThenRestoreWithin30Days()
    {
        var user = NewUser();
        user.Deactivate(Now);
        user.IsDeactivated.ShouldBeTrue();
        user.CanBeRestored(Now.AddDays(29)).ShouldBeTrue();

        user.Restore(Now.AddDays(29));
        user.Status.ShouldBe(UserStatus.Active);
        user.DeactivatedAt.ShouldBeNull();
    }

    [Fact]
    public void Restore_After30Days_Throws()
    {
        var user = NewUser();
        user.Deactivate(Now);
        user.CanBeRestored(Now.AddDays(30)).ShouldBeFalse();
        Should.Throw<DomainException>(() => user.Restore(Now.AddDays(31)));
    }

    [Fact]
    public void Anonymize_ErasesPersonalData()
    {
        var user = NewUser();
        user.UpdateProfile("Олена", "Готую борщі", "Київ");
        user.SetSocialLinks([(SocialLinkType.Website, "https://olena.ua")]);
        user.Deactivate(Now);

        user.Anonymize(Now.AddDays(31));

        user.DisplayName.ShouldBe(User.DeletedDisplayName);
        user.Email.ShouldEndWith("@deleted.invalid");
        user.UserName.ShouldStartWith("deleted_");
        user.HasPassword.ShouldBeFalse();
        user.Bio.ShouldBeNull();
        user.SocialLinks.ShouldBeEmpty();
        user.CanBeRestored(Now.AddDays(31)).ShouldBeFalse();
    }

    [Fact]
    public void Follow_Self_Throws()
    {
        var id = Guid.CreateVersion7();
        Should.Throw<DomainException>(() => Follow.Create(id, id, Now));
    }
}
