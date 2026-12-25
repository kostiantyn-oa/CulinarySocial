using CulinarySocial.Domain.Notifications;

namespace CulinarySocial.Domain.Users;

public enum ThemeMode
{
    /// <summary>Як у системі (prefers-color-scheme)</summary>
    System,
    Light,
    Dark,
}

public enum AccentColor
{
    Mono,
    Purple,
    Yellow,
    Green,
}

/// <summary>Які сповіщення отримувати: true — увімкнено.</summary>
public sealed record NotificationPreferences(bool NewContent, bool Comments, bool Replies, bool Reviews, bool Followers, bool AuthorsChoice)
{
    public static readonly NotificationPreferences Default = new(true, true, true, true, true, true);
}

/// <summary>
/// Налаштування користувача (окрема таблиця, ключ — UserId). Вигляд сайту й сповіщення.
/// Сповіщення зберігаються як «вимкнено» (Mute…): усталено все увімкнено, і наявні рядки в БД
/// після міграції отримують правильне значення false.
/// </summary>
public sealed class UserSettings
{
    private UserSettings() { } // для EF Core

    public UserSettings(Guid userId) => UserId = userId;

    public Guid UserId { get; private set; }
    public ThemeMode ThemeMode { get; private set; } = ThemeMode.System;
    public AccentColor AccentColor { get; private set; } = AccentColor.Mono;

    public bool MuteNewContent { get; private set; }
    public bool MuteComments { get; private set; }
    public bool MuteReplies { get; private set; }
    public bool MuteReviews { get; private set; }
    public bool MuteFollowers { get; private set; }
    public bool MuteAuthorsChoice { get; private set; }

    public void SetAppearance(ThemeMode mode, AccentColor accent)
    {
        ThemeMode = mode;
        AccentColor = accent;
    }

    public void SetNotifications(NotificationPreferences preferences)
    {
        MuteNewContent = !preferences.NewContent;
        MuteComments = !preferences.Comments;
        MuteReplies = !preferences.Replies;
        MuteReviews = !preferences.Reviews;
        MuteFollowers = !preferences.Followers;
        MuteAuthorsChoice = !preferences.AuthorsChoice;
    }

    public NotificationPreferences GetNotifications()
        => new(!MuteNewContent, !MuteComments, !MuteReplies, !MuteReviews, !MuteFollowers, !MuteAuthorsChoice);

    /// <summary>Рішення модераторів приходять завжди: їх не можна вимкнути.</summary>
    public bool Allows(NotificationType type) => type switch
    {
        NotificationType.NewRecipe or NotificationType.NewPost or NotificationType.NewMenuSet => !MuteNewContent,
        NotificationType.NewComment => !MuteComments,
        NotificationType.CommentReply or NotificationType.ReviewReply => !MuteReplies,
        NotificationType.NewReview => !MuteReviews,
        NotificationType.NewFollower => !MuteFollowers,
        NotificationType.AuthorsChoice => !MuteAuthorsChoice,
        _ => true,
    };
}
