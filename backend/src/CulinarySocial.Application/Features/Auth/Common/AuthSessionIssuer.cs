using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Common.Options;
using CulinarySocial.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CulinarySocial.Application.Features.Auth.Common;

/// <summary>Видає пару токенів: access (JWT) + refresh (додається в контекст; зберігає викликач).</summary>
internal sealed class AuthSessionIssuer(
    IApplicationDbContext db,
    IJwtTokenService jwtTokenService,
    IOpaqueTokenService opaqueTokenService,
    IOptions<JwtOptions> jwtOptions,
    TimeProvider timeProvider,
    AvatarUrlResolver avatars)
{
    public async Task<(AuthResult Result, RefreshToken Entity)> IssueAsync(User user, CancellationToken cancellationToken)
    {
        var refreshToken = opaqueTokenService.Generate();
        var expiresAt = timeProvider.GetUtcNow().AddDays(jwtOptions.Value.RefreshTokenDays);

        var entity = new RefreshToken(user.Id, opaqueTokenService.Hash(refreshToken), expiresAt);
        db.RefreshTokens.Add(entity);

        var result = new AuthResult(
            jwtTokenService.CreateAccessToken(user),
            refreshToken,
            expiresAt,
            UserResponse.From(user, await avatars.GetAsync(user.AvatarId, cancellationToken)));

        return (result, entity);
    }
}

/// <summary>Публічна адреса аватара за його MediaId (для /me, входу, профілю).</summary>
internal sealed class AvatarUrlResolver(IApplicationDbContext db, IFileStorage fileStorage)
{
    public async Task<string?> GetAsync(Guid? avatarId, CancellationToken cancellationToken)
    {
        if (avatarId is not { } id)
        {
            return null;
        }

        var path = await db.MediaFiles.AsNoTracking().Where(m => m.Id == id).Select(m => m.Path).FirstOrDefaultAsync(cancellationToken);
        return path is null ? null : fileStorage.GetPublicUrl(path);
    }
}
