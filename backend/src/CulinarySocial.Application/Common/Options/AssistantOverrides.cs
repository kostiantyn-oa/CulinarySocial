using System.Globalization;
using CulinarySocial.Domain.Settings;
using Microsoft.Extensions.Options;

namespace CulinarySocial.Application.Common.Options;

/// <summary>Те, що адміністратор змінив в адмінці; null — діє значення з appsettings.json.</summary>
public sealed record AssistantOverrides(
    bool? Enabled = null, AssistantProvider? Provider = null, string? Model = null, int? UserDailyLimit = null, int? GlobalDailyLimit = null)
{
    private const string Prefix = "Assistant:";

    /// <summary>Пошкоджене значення пропускаємо: краще типове налаштування, ніж сайт, що не запускається.</summary>
    public static AssistantOverrides Parse(IEnumerable<SystemSetting> settings)
    {
        var values = settings.Where(s => s.Key.StartsWith(Prefix, StringComparison.Ordinal)).ToDictionary(s => s.Key[Prefix.Length..], s => s.Value);
        return new AssistantOverrides(
            bool.TryParse(values.GetValueOrDefault(nameof(Enabled)), out var enabled) ? enabled : null,
            Enum.TryParse<AssistantProvider>(values.GetValueOrDefault(nameof(Provider)), out var provider) && Enum.IsDefined(provider) ? provider : null,
            string.IsNullOrWhiteSpace(values.GetValueOrDefault(nameof(Model))) ? null : values[nameof(Model)],
            ReadLimit(nameof(UserDailyLimit)),
            ReadLimit(nameof(GlobalDailyLimit)));

        int? ReadLimit(string key)
            => int.TryParse(values.GetValueOrDefault(key), NumberStyles.None, CultureInfo.InvariantCulture, out var limit) && limit > 0 ? limit : null;
    }

    /// <summary>Рядки для таблиці SystemSettings.</summary>
    public IReadOnlyDictionary<string, string> ToSettings()
    {
        var values = new Dictionary<string, string>();
        Add(nameof(Enabled), Enabled?.ToString());
        Add(nameof(Provider), Provider?.ToString());
        Add(nameof(Model), Model);
        Add(nameof(UserDailyLimit), UserDailyLimit?.ToString(CultureInfo.InvariantCulture));
        Add(nameof(GlobalDailyLimit), GlobalDailyLimit?.ToString(CultureInfo.InvariantCulture));
        return values;

        void Add(string key, string? value)
        {
            if (value is not null)
            {
                values[Prefix + key] = value;
            }
        }
    }

    public void ApplyTo(AssistantOptions options)
    {
        options.Enabled = Enabled ?? options.Enabled;
        options.Provider = Provider ?? options.Provider;
        options.Model = Model ?? options.Model;
        options.UserDailyLimit = UserDailyLimit ?? options.UserDailyLimit;
        options.GlobalDailyLimit = GlobalDailyLimit ?? options.GlobalDailyLimit;
    }
}

/// <summary>
/// Накладає налаштування з адмінки поверх appsettings.json. Працює через стандартний механізм Options, тому помічник
/// і далі читає звичайний IOptionsSnapshot&lt;AssistantOptions&gt; і не знає, звідки взялося значення.
/// Копія в пам'яті: інакше БД довелося б питати на кожен запит. Наповнюється при старті й після кожного збереження.
/// </summary>
public sealed class AssistantOverridesStore : IPostConfigureOptions<AssistantOptions>
{
    private volatile AssistantOverrides _current = new();

    public void Set(AssistantOverrides overrides) => _current = overrides;

    public void PostConfigure(string? name, AssistantOptions options) => _current.ApplyTo(options);
}
