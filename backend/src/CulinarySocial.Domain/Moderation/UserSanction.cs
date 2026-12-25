using CulinarySocial.Domain.Common;

namespace CulinarySocial.Domain.Moderation;

public enum SanctionType
{
    Warning,
    TemporaryBlock,
    PermanentBlock,
}

/// <summary>Попередження або блокування — історія порушень користувача. Поточний стан блокування — в User.</summary>
public sealed class UserSanction : Entity
{
    private UserSanction() { } // для EF Core

    /// <param name="days">Лише для тимчасового блокування</param>
    public UserSanction(Guid userId, SanctionType type, int? days, string reason, Guid moderatorId, DateTimeOffset now)
    {
        if (type == SanctionType.TemporaryBlock != days.HasValue)
        {
            throw new DomainException("Кількість днів вказують лише для тимчасового блокування.");
        }
        if (days is < 1 or > ModerationConstraints.MaxBlockDays)
        {
            throw new DomainException($"Тимчасове блокування — від 1 до {ModerationConstraints.MaxBlockDays} днів.");
        }
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new DomainException("Вкажіть причину.");
        }

        UserId = userId;
        Type = type;
        Until = days is { } value ? now.AddDays(value) : null;
        Reason = reason.Trim();
        ModeratorId = moderatorId;
        CreatedAt = now;
    }

    public Guid UserId { get; private set; }
    public SanctionType Type { get; private set; }
    public DateTimeOffset? Until { get; private set; }
    public string Reason { get; private set; } = null!;
    public Guid ModeratorId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public bool IsBlock => Type != SanctionType.Warning;
}
