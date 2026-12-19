using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Common.Options;
using CulinarySocial.Domain.Users;
using Microsoft.Extensions.Options;

namespace CulinarySocial.Application.Features.Auth.Common;

/// <summary>Видає пару токенів: access (JWT) + refresh (додається в контекст; зберігає викликач).</summary>
internal sealed class AuthSessionIssuer(
    IApplicationDbContext db,
    IJwtTokenService jwtTokenService,
    IOpaqueTokenService opaqueTokenService,
    IOptions<JwtOptions> jwtOptions,
    TimeProvider timeProvider)
{
    public (AuthResult Result, RefreshToken Entity) Issue(User user)
    {
        var refreshToken = opaqueTokenService.Generate();
        var expiresAt = timeProvider.GetUtcNow().AddDays(jwtOptions.Value.RefreshTokenDays);

        var entity = new RefreshToken(user.Id, opaqueTokenService.Hash(refreshToken), expiresAt);
        db.RefreshTokens.Add(entity);

        var result = new AuthResult(
            jwtTokenService.CreateAccessToken(user),
            refreshToken,
            expiresAt,
            UserResponse.From(user));

        return (result, entity);
    }
}
