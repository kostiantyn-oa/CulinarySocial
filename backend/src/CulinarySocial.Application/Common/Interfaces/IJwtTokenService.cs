using CulinarySocial.Domain.Users;

namespace CulinarySocial.Application.Common.Interfaces;

public sealed record AccessToken(string Token, DateTimeOffset ExpiresAt);

public interface IJwtTokenService
{
    /// <summary>Access token (JWT, 15 хв) з id, @username і ролями користувача.</summary>
    AccessToken CreateAccessToken(User user);
}
