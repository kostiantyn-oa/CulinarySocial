using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Common.Options;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Api.Startup;

internal static class SystemSettingsInitializer
{
    /// <summary>Збережені в адмінці налаштування помічника → у пам'ять. Доти діє appsettings.json.</summary>
    public static async Task LoadSystemSettingsAsync(this WebApplication app)
    {
        try
        {
            await using var scope = app.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
            var settings = await db.SystemSettings.AsNoTracking().ToListAsync();
            app.Services.GetRequiredService<AssistantOverridesStore>().Set(AssistantOverrides.Parse(settings));
        }
        catch (Exception ex)
        {
            // Недоступна БД не має зупиняти запуск — діятимуть значення з appsettings.json
            app.Logger.LogWarning(ex, "Не вдалося прочитати налаштування з адмінки.");
        }
    }
}
