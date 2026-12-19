namespace CulinarySocial.Application.Common.Options;

public sealed class GoogleOptions
{
    public const string SectionName = "Google";

    /// <summary>OAuth Client ID (Web application). Лише для перевірки audience ID-токена; секрет не потрібен.</summary>
    public string ClientId { get; set; } = string.Empty;
}
