namespace CulinarySocial.Application.Common.Options;

public enum AssistantProvider
{
    /// <summary>Готові відповіді без мережі — для щоденної розробки</summary>
    Fake,
    OpenRouter,
}

/// <summary>
/// Culinary Assistant. Усе, крім ApiKey, — в appsettings.json; ключ — лише в user-secrets.
/// Увімкнення, тестовий режим, модель і ліміти адміністратор змінює в адмінці — див. AssistantOverridesStore.
/// </summary>
public sealed class AssistantOptions
{
    public const string SectionName = "Assistant";

    public bool Enabled { get; set; } = true;
    public AssistantProvider Provider { get; set; } = AssistantProvider.Fake;

    /// <summary>Лише з user-secrets: dotnet user-secrets set "Assistant:ApiKey" …</summary>
    public string ApiKey { get; set; } = string.Empty;
    public string BaseUrl { get; set; } = "https://openrouter.ai/api/v1/";
    public string Model { get; set; } = "nvidia/nemotron-3.5-super-vl:free";
    /// <summary>Резервна модель: OpenRouter перейде на неї сам, якщо основна недоступна. Лише безкоштовна (:free)!</summary>
    public string FallbackModel { get; set; } = "google/gemma-4-31b-it:free";
    /// <summary>Передавати JSON-схему параметром response_format. Не всі безкоштовні моделі це вміють; схема завжди є і в тексті запиту.</summary>
    public bool UseStructuredOutputs { get; set; }
    public int TimeoutSeconds { get; set; } = 60;

    /// <summary>Скільки відповідей ШІ на день отримує один користувач</summary>
    public int UserDailyLimit { get; set; } = 10;
    /// <summary>Межа на весь сайт: запас під добову квоту OpenRouter (50)</summary>
    public int GlobalDailyLimit { get; set; } = 45;
    public int CacheDays { get; set; } = 30;
}
