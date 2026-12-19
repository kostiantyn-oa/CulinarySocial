using CulinarySocial.Domain.Common;

namespace CulinarySocial.Domain.Users;

/// <summary>
/// Refresh token. У БД лише SHA-256 хеш: витік бази не дає готових токенів.
/// Ротація: при кожному оновленні старий відкликається з посиланням на новий (ReplacedByTokenId),
/// що дозволяє виявити повторне використання вкраденого токена.
/// </summary>
public sealed class RefreshToken : AuditableEntity
{
    public const int TokenHashMaxLength = 64; // SHA-256 у hex

    private RefreshToken() { } // для EF Core

    public RefreshToken(Guid userId, string tokenHash, DateTimeOffset expiresAt)
    {
        UserId = userId;
        TokenHash = tokenHash;
        ExpiresAt = expiresAt;
    }

    public Guid UserId { get; private set; }
    public string TokenHash { get; private set; } = null!;
    public DateTimeOffset ExpiresAt { get; private set; }
    public DateTimeOffset? RevokedAt { get; private set; }
    public Guid? ReplacedByTokenId { get; private set; }

    public bool IsActive(DateTimeOffset now) => RevokedAt is null && ExpiresAt > now;

    public void Revoke(DateTimeOffset now, Guid? replacedByTokenId = null)
    {
        RevokedAt ??= now;
        ReplacedByTokenId ??= replacedByTokenId;
    }
}
