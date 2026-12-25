namespace CulinarySocial.Domain.Settings;

/// <summary>
/// Налаштування сайту, яке адміністратор змінює без перезапуску: пара «ключ — значення» (специфікація).
/// Секретів тут немає: ключ OpenRouter лишається в user-secrets.
/// </summary>
public sealed class SystemSetting
{
    public const int KeyMaxLength = 100;
    public const int ValueMaxLength = 500;

    private SystemSetting() { } // для EF Core

    public SystemSetting(string key, string value)
    {
        Key = key;
        Value = value;
    }

    public string Key { get; private set; } = null!;
    public string Value { get; private set; } = null!;

    public void Change(string value) => Value = value;
}
