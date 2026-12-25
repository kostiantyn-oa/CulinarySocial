using CulinarySocial.Domain.Common;

namespace CulinarySocial.Domain.Notifications;

public enum NotificationType
{
    /// <summary>Нове від автора з підписок</summary>
    NewRecipe,
    NewPost,
    NewMenuSet,
    /// <summary>Новий коментар під моїм рецептом, постом або сетом</summary>
    NewComment,
    /// <summary>Відповідь на мій коментар</summary>
    CommentReply,
    /// <summary>Новий відгук до мого рецепта</summary>
    NewReview,
    /// <summary>Автор рецепта відповів на мій відгук</summary>
    ReviewReply,
    NewFollower,
    /// <summary>Мій відгук позначено «Вибір автора»</summary>
    AuthorsChoice,
    VerificationApproved,
    VerificationRejected,
    /// <summary>Модерація приховала мій контент (сама або автоматично після п'яти скарг)</summary>
    ContentHidden,
    ContentDeleted,
    ContentRestored,
    /// <summary>Повторна перевірка: контент лишився прихованим</summary>
    AppealRejected,
    Warning,
    Blocked,
    /// <summary>Запропонований мною інгредієнт не прийнято — у рецепті його варто замінити</summary>
    IngredientRejected,
}

public static class NotificationConstraints
{
    /// <summary>Коментар модератора (заявка, приховування контенту)</summary>
    public const int TextMaxLength = 500;
}

/// <summary>
/// Сповіщення одному користувачу. Зберігає лише посилання на подію, а не готовий текст:
/// назва рецепта й текст коментаря читаються під час показу, тож завжди актуальні,
/// а видалений образливий коментар не лишається у сповіщеннях.
/// </summary>
public sealed class Notification : Entity
{
    private Notification() { } // для EF Core

    public Notification(Guid userId, NotificationType type, Guid? actorId, DateTimeOffset createdAt)
    {
        if (userId == actorId)
        {
            throw new DomainException("Про власні дії сповіщати не потрібно.");
        }

        UserId = userId;
        Type = type;
        ActorId = actorId;
        CreatedAt = createdAt;
    }

    /// <summary>Кому</summary>
    public Guid UserId { get; private set; }
    public NotificationType Type { get; private set; }
    /// <summary>Хто спричинив; null — рішення модератора (ім'я модератора не розкриваємо)</summary>
    public Guid? ActorId { get; private set; }

    public Guid? RecipeId { get; init; }
    public Guid? BlogPostId { get; init; }
    public Guid? MenuSetId { get; init; }
    public Guid? ReviewId { get; init; }
    public Guid? CommentId { get; init; }
    /// <summary>Пояснення модератора</summary>
    public string? Text { get; init; }

    public DateTimeOffset CreatedAt { get; private set; }
    /// <summary>null — ще не прочитано</summary>
    public DateTimeOffset? ReadAt { get; private set; }

    public bool IsRead => ReadAt is not null;

    /// <summary>Повторне прочитання не змінює час першого.</summary>
    public void MarkRead(DateTimeOffset now) => ReadAt ??= now;
}
