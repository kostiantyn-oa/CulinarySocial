using CulinarySocial.Domain.Common;

namespace CulinarySocial.Domain.Users;

/// <summary>Одноразовий токен з листа (підтвердження email, скидання пароля). Зберігається як хеш; після використання видаляється.</summary>
public sealed class EmailToken : AuditableEntity
{
    private EmailToken() { } // для EF Core

    public EmailToken(Guid userId, EmailTokenType type, string tokenHash, DateTimeOffset expiresAt)
    {
        UserId = userId;
        Type = type;
        TokenHash = tokenHash;
        ExpiresAt = expiresAt;
    }

    public Guid UserId { get; private set; }
    public EmailTokenType Type { get; private set; }
    public string TokenHash { get; private set; } = null!;
    public DateTimeOffset ExpiresAt { get; private set; }

    public bool IsExpired(DateTimeOffset now) => ExpiresAt <= now;
}
