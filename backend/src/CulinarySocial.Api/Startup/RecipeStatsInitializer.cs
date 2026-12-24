using CulinarySocial.Application.Common.Interfaces;

namespace CulinarySocial.Api.Startup;

internal static class RecipeStatsInitializer
{
    /// <summary>Перший запуск після появи статистики: лайки й збереження минулих днів потрапляють на графіки.</summary>
    public static async Task BackfillRecipeStatsAsync(this WebApplication app)
    {
        try
        {
            await using var scope = app.Services.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<IRecipeStatsStore>().BackfillAsync(CancellationToken.None);
        }
        catch (Exception ex)
        {
            // як і з довідниками: без міграції сайт має запуститися, лише з попередженням
            app.Logger.LogWarning(ex, "Не вдалося заповнити статистику рецептів.");
        }
    }
}
