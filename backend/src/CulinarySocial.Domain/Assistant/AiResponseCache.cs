namespace CulinarySocial.Domain.Assistant;

/// <summary>Кеш перевірених відповідей. Ключ — хеш: рецепт + його версія + тип запиту + параметри (специфікація).</summary>
public sealed class AiResponseCache
{
    private AiResponseCache() { } // для EF Core

    public AiResponseCache(string keyHash, string responseJson, string model, DateTimeOffset expiresAt)
    {
        KeyHash = keyHash;
        Refresh(responseJson, model, expiresAt);
    }

    /// <summary>SHA-256 у hex — 64 символи</summary>
    public string KeyHash { get; private set; } = null!;
    public string ResponseJson { get; private set; } = null!;
    public string Model { get; private set; } = null!;
    public DateTimeOffset ExpiresAt { get; private set; }

    public void Refresh(string responseJson, string model, DateTimeOffset expiresAt)
    {
        ResponseJson = responseJson;
        Model = model;
        ExpiresAt = expiresAt;
    }
}
