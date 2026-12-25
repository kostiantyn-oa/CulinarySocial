using CulinarySocial.Domain.Common;
using CulinarySocial.Domain.Notifications;
using CulinarySocial.Domain.Users;
using Shouldly;

namespace CulinarySocial.Domain.Tests.Notifications;

public class NotificationTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 25, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Create_ForOwnAction_Throws()
    {
        var me = Guid.NewGuid();
        Should.Throw<DomainException>(() => new Notification(me, NotificationType.NewReview, me, Now));
    }

    [Fact]
    public void MarkRead_Twice_KeepsFirstTime()
    {
        var notification = new Notification(Guid.NewGuid(), NotificationType.NewFollower, Guid.NewGuid(), Now);
        notification.IsRead.ShouldBeFalse();

        notification.MarkRead(Now.AddMinutes(1));
        notification.MarkRead(Now.AddHours(1));

        notification.IsRead.ShouldBeTrue();
        notification.ReadAt.ShouldBe(Now.AddMinutes(1));
    }

    [Fact]
    public void NewSettings_AllowEverything()
    {
        var settings = new UserSettings(Guid.NewGuid());
        settings.GetNotifications().ShouldBe(NotificationPreferences.Default);
        Enum.GetValues<NotificationType>().Where(t => !settings.Allows(t)).ShouldBeEmpty();
    }

    [Fact]
    public void ModeratorDecisions_CannotBeMuted()
    {
        var settings = new UserSettings(Guid.NewGuid());
        settings.SetNotifications(new NotificationPreferences(false, false, false, false, false, false));

        string.Join(' ', Enum.GetValues<NotificationType>().Where(settings.Allows))
            .ShouldBe("VerificationApproved VerificationRejected ContentHidden ContentDeleted ContentRestored AppealRejected Warning Blocked IngredientRejected");
    }

    [Theory]
    [InlineData(NotificationType.NewComment, true)]
    [InlineData(NotificationType.CommentReply, false)]
    [InlineData(NotificationType.ReviewReply, false)]
    [InlineData(NotificationType.NewMenuSet, true)]
    public void Settings_MuteOnlyChosenKind(NotificationType type, bool expected)
    {
        var settings = new UserSettings(Guid.NewGuid());
        settings.SetNotifications(NotificationPreferences.Default with { Replies = false });
        settings.Allows(type).ShouldBe(expected);
    }

    [Fact]
    public void SetNotifications_DoesNotTouchAppearance()
    {
        var settings = new UserSettings(Guid.NewGuid());
        settings.SetAppearance(ThemeMode.Dark, AccentColor.Green);
        settings.SetNotifications(NotificationPreferences.Default with { Followers = false });
        settings.ThemeMode.ShouldBe(ThemeMode.Dark);
        settings.GetNotifications().Followers.ShouldBeFalse();
    }
}
