using CulinarySocial.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Auth.Logout;

/// <summary>Вихід: відкликає refresh token з cookie. Ідемпотентний — повторний вихід не помилка.</summary>
public sealed record LogoutCommand(string? RefreshToken) : IRequest;

internal sealed class LogoutCommandHandler(
    IApplicationDbContext db,
    IOpaqueTokenService opaqueTokenService,
    TimeProvider timeProvider)
    : IRequestHandler<LogoutCommand>
{
    public async Task Handle(LogoutCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(request.RefreshToken))
        {
            return;
        }

        var hash = opaqueTokenService.Hash(request.RefreshToken);
        var stored = await db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == hash, cancellationToken);
        if (stored is null)
        {
            return;
        }

        stored.Revoke(timeProvider.GetUtcNow());
        await db.SaveChangesAsync(cancellationToken);
    }
}
