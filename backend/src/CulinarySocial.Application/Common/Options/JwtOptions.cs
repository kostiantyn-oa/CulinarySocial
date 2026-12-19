namespace CulinarySocial.Application.Common.Options;

/// <summary>Налаштування токенів. Secret — лише з user-secrets, решта — з appsettings.json.</summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "CulinarySocial";
    public string Audience { get; set; } = "CulinarySocial";
    public string Secret { get; set; } = string.Empty;
    public int AccessTokenMinutes { get; set; } = 15;
    public int RefreshTokenDays { get; set; } = 14;
}
