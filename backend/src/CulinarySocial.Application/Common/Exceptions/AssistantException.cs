namespace CulinarySocial.Application.Common.Exceptions;

public enum AssistantError
{
    /// <summary>Вичерпано особистий денний ліміт (429)</summary>
    UserLimit,
    /// <summary>Вичерпано ліміт сайту або сервісу (429)</summary>
    ServiceLimit,
    /// <summary>Сервіс не відповідає або вимкнений (503)</summary>
    Unavailable,
    /// <summary>Двічі не вдалося отримати правильну відповідь (502)</summary>
    InvalidResponse,
}

/// <summary>
/// Помічник не може відповісти. Решта сайту працює далі (graceful degradation),
/// тому це окремий виняток зі зрозумілим текстом, а не «внутрішня помилка».
/// </summary>
public sealed class AssistantException(AssistantError error, string message, DateTimeOffset? availableAt = null) : Exception(message)
{
    public AssistantError Error { get; } = error;
    public DateTimeOffset? AvailableAt { get; } = availableAt;
}
