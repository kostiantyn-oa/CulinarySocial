using CulinarySocial.Application.Features.Auth.Common;

namespace CulinarySocial.Api.Auth;

/// <summary>
/// Refresh token живе лише в httpOnly cookie: JavaScript (а отже й XSS) його не прочитає.
/// Path=/api/auth — браузер надсилає cookie тільки на ендпоїнти автентифікації.
/// </summary>
internal static class RefreshTokenCookie
{
    public const string Name = "cs_refresh";
    private const string Path = "/api/auth";

    public static void Set(HttpResponse response, AuthResult result)
        => response.Cookies.Append(Name, result.RefreshToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = true, // localhost браузери вважають безпечним контекстом навіть по http
            SameSite = SameSiteMode.Strict, // cookie не надсилається з чужих сайтів (захист від CSRF)
            Path = Path,
            Expires = result.RefreshTokenExpiresAt,
            IsEssential = true,
        });

    public static string? Read(HttpRequest request) => request.Cookies[Name];

    public static void Delete(HttpResponse response)
        => response.Cookies.Delete(Name, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Path = Path,
        });
}
