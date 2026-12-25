using CulinarySocial.Domain.Common;

namespace CulinarySocial.Domain.Moderation;

public enum ModerationActionType
{
    /// <summary>Скарги відхилено: порушення немає</summary>
    ReportsRejected,
    /// <summary>Система: набралося п'ять скарг</summary>
    AutoHidden,
    ContentHidden,
    ContentDeleted,
    ContentRestored,
    /// <summary>Повторна перевірка: контент лишився прихованим</summary>
    AppealRejected,
    UserWarned,
    UserBlocked,
    UserUnblocked,
    VerificationApproved,
    VerificationRejected,
    IngredientApproved,
    IngredientRejected,
    IngredientMerged,
    /// <summary>Адміністратор надав або зняв ролі</summary>
    RolesChanged,
}

/// <summary>
/// Запис журналу модерації: хто, що, коли й чому. Лише додається — методів зміни немає.
/// Label — назва об'єкта на момент дії: журнал має лишатися зрозумілим і після видалення самого об'єкта.
/// </summary>
public sealed class ModerationAction : Entity
{
    private ModerationAction() { } // для EF Core

    /// <param name="moderatorId">null — дію виконала система</param>
    public ModerationAction(
        Guid? moderatorId, ModerationActionType type, ModerationTargetType targetType, Guid targetId, string label, string? reason, DateTimeOffset createdAt)
    {
        ModeratorId = moderatorId;
        Type = type;
        TargetType = targetType;
        TargetId = targetId;
        Label = label.Length <= ModerationConstraints.LabelMaxLength ? label : label[..(ModerationConstraints.LabelMaxLength - 1)] + "…";
        Reason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        CreatedAt = createdAt;
    }

    public Guid? ModeratorId { get; private set; }
    public ModerationActionType Type { get; private set; }
    public ModerationTargetType TargetType { get; private set; }
    public Guid TargetId { get; private set; }
    public string Label { get; private set; } = null!;
    public string? Reason { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
}
