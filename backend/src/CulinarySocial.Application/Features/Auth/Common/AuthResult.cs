using CulinarySocial.Application.Common.Interfaces;

namespace CulinarySocial.Application.Features.Auth.Common;

/// <summary>
/// Результат входу. RefreshToken віддається лише контролеру — той кладе його в httpOnly cookie,
/// у тіло відповіді він не потрапляє (JavaScript його не бачить).
/// </summary>
public sealed record AuthResult(
    AccessToken AccessToken,
    string RefreshToken,
    DateTimeOffset RefreshTokenExpiresAt,
    UserResponse User,
    bool IsNewUser = false);

/// <summary>
/// Тіло відповіді на вхід/реєстрацію/оновлення. IsNewUser = true лише при першому вході через Google —
/// фронтенд показує «Ваш @username: …, змінити можна в налаштуваннях».
/// </summary>
public sealed record AuthResponse(string AccessToken, DateTimeOffset AccessTokenExpiresAt, UserResponse User, bool IsNewUser)
{
    public static AuthResponse From(AuthResult result)
        => new(result.AccessToken.Token, result.AccessToken.ExpiresAt, result.User, result.IsNewUser);
}
