namespace CulinarySocial.Domain.Users;

public enum ThemeMode
{
    /// <summary>Як у системі (prefers-color-scheme)</summary>
    System,
    Light,
    Dark,
}

public enum AccentColor
{
    Mono,
    Purple,
    Yellow,
    Green,
}

/// <summary>
/// Налаштування користувача (окрема таблиця, ключ — UserId). Зараз — вигляд сайту;
/// налаштування сповіщень додаються на етапі 9.
/// </summary>
public sealed class UserSettings
{
    private UserSettings() { } // для EF Core

    public UserSettings(Guid userId) => UserId = userId;

    public Guid UserId { get; private set; }
    public ThemeMode ThemeMode { get; private set; } = ThemeMode.System;
    public AccentColor AccentColor { get; private set; } = AccentColor.Mono;

    public void SetAppearance(ThemeMode mode, AccentColor accent)
    {
        ThemeMode = mode;
        AccentColor = accent;
    }
}
