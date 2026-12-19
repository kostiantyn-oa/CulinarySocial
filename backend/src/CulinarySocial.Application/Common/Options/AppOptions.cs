namespace CulinarySocial.Application.Common.Options;

public sealed class AppOptions
{
    public const string SectionName = "App";

    /// <summary>Адреса фронтенда для посилань у листах.</summary>
    public string FrontendUrl { get; set; } = "http://localhost:5173";
}
