using CulinarySocial.Domain.Common;

namespace CulinarySocial.Domain.Assistant;

/// <summary>Сценарій помічника. Зберігається рядком: журнал читатимуть в адмінці (етап 10).</summary>
public enum AiRequestType
{
    Substitute,
    DietAdapt,
    ScalingTips,
    Ask,
    SearchByDescription,
    ParseIngredients,
    RecognizePhoto,
}

public enum AiRequestStatus
{
    Success,
    /// <summary>Двічі не вдалося отримати JSON за схемою</summary>
    InvalidResponse,
    /// <summary>Сервіс не відповів або повернув помилку</summary>
    Unavailable,
    /// <summary>Сервіс відповів 429</summary>
    RateLimited,
}

/// <summary>
/// Журнал звернень до ШІ (специфікація): для лімітів, статистики в адмінці й оцінок «корисно / некорисно».
/// Тексту запиту тут немає навмисно — лише тип, модель, токени, час і статус.
/// </summary>
public sealed class AiRequestLog : Entity
{
    public const int ModelMaxLength = 120;

    private AiRequestLog() { } // для EF Core

    public AiRequestLog(
        Guid userId, AiRequestType type, string model, AiRequestStatus status,
        int attempts, int tokens, int durationMs, bool cacheHit, bool isMock, DateTimeOffset createdAt)
    {
        UserId = userId;
        Type = type;
        Model = model.Length > ModelMaxLength ? model[..ModelMaxLength] : model;
        Status = status;
        Attempts = attempts;
        Tokens = tokens;
        DurationMs = durationMs;
        CacheHit = cacheHit;
        IsMock = isMock;
        CreatedAt = createdAt;
    }

    public Guid UserId { get; private set; }
    public AiRequestType Type { get; private set; }
    public string Model { get; private set; } = null!;
    public AiRequestStatus Status { get; private set; }
    /// <summary>Скільки разів справді зверталися до сервісу: повторна спроба теж витрачає добову квоту</summary>
    public int Attempts { get; private set; }
    public int Tokens { get; private set; }
    public int DurationMs { get; private set; }
    public bool CacheHit { get; private set; }
    /// <summary>Відповідь mock-реалізації — не враховується в глобальній межі</summary>
    public bool IsMock { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
}
