namespace CulinarySocial.Application.Common.Interfaces;

/// <summary>
/// Випадкові непрозорі токени (refresh, посилання з листів). Клієнт отримує сам токен,
/// у БД зберігається лише його SHA-256 хеш.
/// </summary>
public interface IOpaqueTokenService
{
    string Generate();
    string Hash(string token);
}
