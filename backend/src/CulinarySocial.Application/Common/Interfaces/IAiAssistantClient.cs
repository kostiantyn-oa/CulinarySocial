using CulinarySocial.Domain.Assistant;

namespace CulinarySocial.Application.Common.Interfaces;

/// <summary>Зображення для моделі: уже перевірене, зменшене й без метаданих.</summary>
public sealed record AiImage(byte[] Content, string ContentType);

/// <param name="Instructions">Роль і правила (system)</param>
/// <param name="Payload">Компактний JSON із даними (user) — без імені й email користувача</param>
/// <param name="ResponseSchema">JSON Schema очікуваної відповіді</param>
public sealed record AiPrompt(AiRequestType Type, string Instructions, string Payload, string ResponseSchema, AiImage? Image = null);

/// <param name="Content">Відповідь моделі як є; розбір і перевірка — в AssistantRunner</param>
/// <param name="Model">Модель, яка справді відповіла (могла бути резервна)</param>
public sealed record AiCompletion(string Content, string Model, int Tokens);

public enum AiFailure
{
    /// <summary>Мережа, таймаут, 5xx — варто спробувати ще раз</summary>
    Unavailable,
    /// <summary>429 — повторювати немає сенсу</summary>
    RateLimited,
    /// <summary>Неправильний ключ чи налаштування — повторювати немає сенсу</summary>
    Misconfigured,
}

public sealed class AiClientException(AiFailure failure, string message, Exception? inner = null) : Exception(message, inner)
{
    public AiFailure Failure { get; } = failure;
}

/// <summary>
/// Один запит до мовної моделі. Реалізації в Infrastructure: OpenRouterClient і FakeAiAssistantClient,
/// перемикаються в конфігурації (Assistant:Provider). Ліміти, кеш, повтор і журнал — не тут,
/// а в AssistantRunner: вони однакові для обох.
/// </summary>
public interface IAiAssistantClient
{
    bool IsMock { get; }
    /// <summary>Основна модель — для журналу невдалих запитів і ключа кешу</summary>
    string Model { get; }
    Task<AiCompletion> CompleteAsync(AiPrompt prompt, CancellationToken cancellationToken);
}
