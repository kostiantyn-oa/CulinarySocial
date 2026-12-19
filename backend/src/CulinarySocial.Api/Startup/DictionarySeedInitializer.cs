using CulinarySocial.Infrastructure.Persistence.Seeding;

namespace CulinarySocial.Api.Startup;

internal static class DictionarySeedInitializer
{
    /// <summary>Початкові дані довідників при старті (додаються лише відсутні записи).</summary>
    public static async Task SeedDictionariesAsync(this WebApplication app)
    {
        try
        {
            await using var scope = app.Services.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<DictionarySeeder>().SeedAsync();
        }
        catch (Exception ex)
        {
            // Недоступна БД або не застосовані міграції не мають зупиняти запуск — лише попередження
            app.Logger.LogWarning(ex, "Не вдалося заповнити довідники початковими даними.");
        }
    }
}
