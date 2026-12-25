using CulinarySocial.Domain.Common;

namespace CulinarySocial.Domain.Moderation;

public enum ReportReason
{
    Spam,
    Offensive,
    Plagiarism,
    /// <summary>Лише для рецептів: в інших об'єктів категорії немає</summary>
    WrongCategory,
    Other,
}

public enum ReportStatus
{
    Pending,
    /// <summary>Порушення немає</summary>
    Rejected,
    /// <summary>Модератор вжив заходів</summary>
    Resolved,
}

/// <summary>
/// Скарга. Об'єкт — пара TargetType + TargetId без зовнішнього ключа (специфікація): типів шість.
/// Одна людина скаржиться на об'єкт один раз, тож п'ять скарг — це п'ять різних людей.
/// </summary>
public sealed class Report : Entity
{
    private Report() { } // для EF Core

    public Report(Guid reporterId, ModerationTargetType targetType, Guid targetId, ReportReason reason, string? comment, DateTimeOffset createdAt)
    {
        var text = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();
        if (targetType == ModerationTargetType.Ingredient)
        {
            throw new DomainException("На інгредієнт поскаржитися не можна.");
        }
        if (reason == ReportReason.WrongCategory && targetType != ModerationTargetType.Recipe)
        {
            throw new DomainException("Неправильна категорія буває лише в рецепта.");
        }
        if (reason == ReportReason.Other && text is null)
        {
            throw new DomainException("Поясніть, що не так.");
        }
        if (text?.Length > ModerationConstraints.CommentMaxLength)
        {
            throw new DomainException($"Коментар — не більше {ModerationConstraints.CommentMaxLength} символів.");
        }

        ReporterId = reporterId;
        TargetType = targetType;
        TargetId = targetId;
        Reason = reason;
        Comment = text;
        CreatedAt = createdAt;
    }

    public Guid ReporterId { get; private set; }
    public ModerationTargetType TargetType { get; private set; }
    public Guid TargetId { get; private set; }
    public ReportReason Reason { get; private set; }
    public string? Comment { get; private set; }
    public ReportStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public void Close(ReportStatus status)
    {
        if (status == ReportStatus.Pending || Status != ReportStatus.Pending)
        {
            throw new DomainException("Скаргу вже розглянуто.");
        }
        Status = status;
    }
}
