using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Features.Auth.Common;
using CulinarySocial.Domain.Users;
using Shouldly;

namespace CulinarySocial.Application.Tests.Features.Me;

public sealed class AccountStatusGuardTests
{
    private static readonly DateTimeOffset Deleted = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

    private static User DeletedUser()
    {
        var user = User.CreateWithPassword("a@b.com", "olena", "Олена", "hash");
        user.Deactivate(Deleted);
        return user;
    }

    [Fact]
    public void Deactivated_WithoutConsent_AsksToRestore()
    {
        var error = Should.Throw<AccountDeactivatedException>(
            () => AccountStatusGuard.EnsureCanSignIn(DeletedUser(), Deleted.AddDays(5), restore: false));

        error.RestoreUntil.ShouldBe(Deleted.AddDays(30));
    }

    [Fact]
    public void Deactivated_WithConsent_Restores()
    {
        var user = DeletedUser();
        AccountStatusGuard.EnsureCanSignIn(user, Deleted.AddDays(5), restore: true);

        user.Status.ShouldBe(UserStatus.Active);
    }

    [Fact]
    public void Deactivated_After30Days_Forbidden()
        => Should.Throw<ForbiddenAccessException>(
            () => AccountStatusGuard.EnsureCanSignIn(DeletedUser(), Deleted.AddDays(31), restore: true));

    [Fact]
    public void Refresh_OfDeactivated_Forbidden()
        => Should.Throw<ForbiddenAccessException>(() => AccountStatusGuard.EnsureCanSignIn(DeletedUser(), Deleted.AddDays(1)));

    [Fact]
    public void Active_PassesWithoutChanges()
    {
        var user = User.CreateWithPassword("a@b.com", "olena", "Олена", "hash");
        AccountStatusGuard.EnsureCanSignIn(user, Deleted, restore: false);
        user.Status.ShouldBe(UserStatus.Active);
    }
}
