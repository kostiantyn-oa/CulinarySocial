namespace CulinarySocial.Domain.Moderation;

public static class ModerationConstraints
{
    /// <summary>Після стількох скарг контент ховається автоматично до рішення модератора (специфікація)</summary>
    public const int AutoHideReports = 5;

    public const int ReasonMaxLength = 400;
    /// <summary>Коментар до скарги, пояснення до повторної перевірки</summary>
    public const int CommentMaxLength = 500;
    /// <summary>Назва або початок тексту в журналі</summary>
    public const int LabelMaxLength = 200;
    public const int MaxBlockDays = 365;
}

/// <summary>Об'єкти модерації. Перші шість — те, на що можна поскаржитися; інгредієнт буває лише в журналі.</summary>
public enum ModerationTargetType
{
    Recipe,
    Post,
    MenuSet,
    Comment,
    Review,
    User,
    Ingredient,
}
