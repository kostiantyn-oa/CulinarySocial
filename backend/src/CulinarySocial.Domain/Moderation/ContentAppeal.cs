using CulinarySocial.Domain.Common;

namespace CulinarySocial.Domain.Moderation;

public enum AppealStatus
{
    Pending,
    /// <summary>Контент повернуто на сайт</summary>
    Approved,
    Rejected,
}

/// <summary>Прохання автора повторно перевірити прихований рецепт, пост або сет після виправлення.</summary>
public sealed class ContentAppeal : Entity
{
    private ContentAppeal() { } // для EF Core

    public ContentAppeal(Guid userId, ModerationTargetType targetType, Guid targetId, string? message, DateTimeOffset createdAt)
    {
        if (!Supports(targetType))
        {
            throw new DomainException("Повторна перевірка доступна для рецептів, постів і сетів меню.");
        }
        var text = string.IsNullOrWhiteSpace(message) ? null : message.Trim();
        if (text?.Length > ModerationConstraints.CommentMaxLength)
        {
            throw new DomainException($"Пояснення — не більше {ModerationConstraints.CommentMaxLength} символів.");
        }

        UserId = userId;
        TargetType = targetType;
        TargetId = targetId;
        Message = text;
        CreatedAt = createdAt;
    }

    public Guid UserId { get; private set; }
    public ModerationTargetType TargetType { get; private set; }
    public Guid TargetId { get; private set; }
    public string? Message { get; private set; }
    public AppealStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Коментар і відгук автор може лише побачити прихованими: виправляти там нічого.</summary>
    public static bool Supports(ModerationTargetType type)
        => type is ModerationTargetType.Recipe or ModerationTargetType.Post or ModerationTargetType.MenuSet;

    public void Close(AppealStatus status)
    {
        if (status == AppealStatus.Pending || Status != AppealStatus.Pending)
        {
            throw new DomainException("Запит уже розглянуто.");
        }
        Status = status;
    }
}
