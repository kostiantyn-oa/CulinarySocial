using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CulinarySocial.Application.Features.Assistant.Common;

/// <summary>JSON для розмови з моделлю: компактний запит і поблажливий розбір відповіді.</summary>
internal static class AiJson
{
    private static readonly JsonSerializerOptions WriteOptions = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        // кирилиця літерами, а не \u0431: інакше запит у кілька разів довший у токенах
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() },
    };

    private static readonly JsonSerializerOptions ReadOptions = new(JsonSerializerDefaults.Web)
    {
        NumberHandling = JsonNumberHandling.AllowReadingFromString,
        AllowTrailingCommas = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
    };

    public static string Write<T>(T value) => JsonSerializer.Serialize(value, WriteOptions);

    /// <summary>
    /// Моделі інколи загортають JSON у ```json … ``` або пишуть перед ним кілька слів —
    /// беремо вміст від першої «{» до останньої «}». null — це не JSON або не за схемою.
    /// </summary>
    public static T? TryRead<T>(string? content) where T : class
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            return null;
        }

        // міркування «думаючих» моделей можуть містити дужки — відкидаємо їх
        var thinkEnd = content.LastIndexOf("</think>", StringComparison.OrdinalIgnoreCase);
        var text = thinkEnd >= 0 ? content[(thinkEnd + "</think>".Length)..] : content;
        var start = text.IndexOf('{');
        var end = text.LastIndexOf('}');
        if (start < 0 || end <= start)
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<T>(text[start..(end + 1)], ReadOptions);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
