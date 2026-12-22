using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Features.Auth.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CulinarySocial.Application.Features.Auth.Refresh;

public sealed record RefreshSessionCommand(string RefreshToken) : IRequest<AuthResult>;

/// <summary>
/// Ротація refresh token: старий відкликається, видається новий.
/// Повторне використання вже відкликаного токена = ознака крадіжки → відкликаються всі сесії користувача.
/// </summary>
internal sealed class RefreshSessionCommandHandler(
    IApplicationDbContext db,
    IOpaqueTokenService opaqueTokenService,
    AuthSessionIssuer sessionIssuer,
    TimeProvider timeProvider,
    ILogger<RefreshSessionCommandHandler> logger)
    : IRequestHandler<RefreshSessionCommand, AuthResult>
{
    private const string SessionEnded = "Сесію завершено. Увійдіть знову.";

    /// <summary>
    /// Дві вкладки можуть одночасно оновити сесію тим самим токеном. Друга отримає 401,
    /// але це не крадіжка: cookie вже містить новий токен, і повторна спроба вдасться.
    /// </summary>
    private static readonly TimeSpan RotationGracePeriod = TimeSpan.FromSeconds(30);

    public async Task<AuthResult> Handle(RefreshSessionCommand request, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var hash = opaqueTokenService.Hash(request.RefreshToken);

        var stored = await db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == hash, cancellationToken)
            ?? throw new UnauthorizedException(SessionEnded);

        if (stored.RevokedAt is { } revokedAt)
        {
            var rotatedJustNow = stored.ReplacedByTokenId is not null && now - revokedAt < RotationGracePeriod;
            if (!rotatedJustNow)
            {
                await RevokeAllSessionsAsync(stored.UserId, now, cancellationToken);
                logger.LogWarning("Повторне використання відкликаного refresh token користувача {UserId}: усі сесії завершено.", stored.UserId);
            }

            throw new UnauthorizedException(SessionEnded);
        }

        if (!stored.IsActive(now))
        {
            throw new UnauthorizedException(SessionEnded);
        }

        var user = await db.Users
            .Include(u => u.Roles)
            .FirstOrDefaultAsync(u => u.Id == stored.UserId, cancellationToken)
            ?? throw new UnauthorizedException(SessionEnded);

        AccountStatusGuard.EnsureCanSignIn(user, now);

        var (result, newToken) = await sessionIssuer.IssueAsync(user, cancellationToken);
        stored.Revoke(now, newToken.Id);

        await db.SaveChangesAsync(cancellationToken);
        return result;
    }

    private async Task RevokeAllSessionsAsync(Guid userId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var active = await db.RefreshTokens
            .Where(t => t.UserId == userId && t.RevokedAt == null)
            .ToListAsync(cancellationToken);
        foreach (var token in active)
        {
            token.Revoke(now);
        }
        await db.SaveChangesAsync(cancellationToken);
    }
}
