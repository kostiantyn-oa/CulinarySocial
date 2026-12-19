namespace CulinarySocial.Application.Common.Security;

/// <summary>Назви claims у JWT (короткі стандартні, без мапінгу на довгі URI Microsoft).</summary>
public static class AppClaimTypes
{
    public const string UserId = "sub";
    public const string UserName = "username";
    public const string Role = "role";
    public const string TokenId = "jti";
}
