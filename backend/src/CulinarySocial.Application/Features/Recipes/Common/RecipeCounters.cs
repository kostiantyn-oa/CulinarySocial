using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Common.Time;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Recipes.Common;

/// <summary>
/// Денормалізовані лічильники рецепта (специфікація). Перераховуються одним UPDATE з підзапитом
/// від фактичних рядків — не «+1/−1», тож паралельні лайки не збивають число, а помилка сама
/// виправляється наступною дією. ExecuteUpdate не чіпає UpdatedAt: лайк — не редагування рецепта.
/// Без IgnoreQueryFilters: він вимкнув би фільтр м'якого видалення й у підзапиті — і видалені
/// відгуки рахувалися б далі. DeletedAt == null у підзапиті — явний запобіжник.
/// Разом із лічильниками оновлюється сьогоднішній рядок статистики. Минулі дні не переписуються:
/// знятий сьогодні вчорашній лайк учорашнього графіка не змінює.
/// </summary>
internal sealed class RecipeCounters(IApplicationDbContext db, IRecipeStatsStore stats, TimeProvider timeProvider)
{
    public Task RefreshLikesAsync(Guid recipeId, CancellationToken cancellationToken)
        => RefreshLikesAsync([recipeId], cancellationToken);

    public async Task RefreshLikesAsync(IReadOnlyCollection<Guid> recipeIds, CancellationToken cancellationToken)
    {
        if (recipeIds.Count == 0)
        {
            return;
        }

        var ids = recipeIds.Distinct().ToList();
        await db.Recipes
            .Where(r => ids.Contains(r.Id))
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.LikesCount, r => db.RecipeLikes.Count(l => l.RecipeId == r.Id)), cancellationToken);
        await RefreshTodayAsync(ids, cancellationToken);
    }

    /// <summary>
    /// Збереження = скільки людей зберегли рецепт, а не в скількох колекціях він лежить:
    /// інакше один користувач із п'ятьма колекціями накрутив би п'ять збережень.
    /// </summary>
    public async Task RefreshSavesAsync(IReadOnlyCollection<Guid> recipeIds, CancellationToken cancellationToken)
    {
        if (recipeIds.Count == 0)
        {
            return;
        }

        var ids = recipeIds.Distinct().ToList();
        await db.Recipes
            .Where(r => ids.Contains(r.Id))
            .ExecuteUpdateAsync(s => s.SetProperty(
                r => r.SavesCount,
                r => db.CollectionRecipes.Where(x => x.RecipeId == r.Id)
                    .Join(db.Collections, x => x.CollectionId, c => c.Id, (x, c) => c.UserId)
                    .Distinct().Count()), cancellationToken);
        await RefreshTodayAsync(ids, cancellationToken);
    }

    private Task RefreshTodayAsync(IReadOnlyCollection<Guid> recipeIds, CancellationToken cancellationToken)
    {
        var today = KyivTime.DateOf(timeProvider.GetUtcNow());
        return stats.RefreshDayAsync(recipeIds, today, KyivTime.StartOf(today), KyivTime.StartOf(today.AddDays(1)), cancellationToken);
    }

    /// <summary>Середня оцінка й кількість — лише за невидаленими відгуками (фільтр м'якого видалення).</summary>
    public async Task RefreshRatingAsync(Guid recipeId, CancellationToken cancellationToken)
    {
        await db.Recipes
            .Where(r => r.Id == recipeId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(r => r.RatingCount, r => db.Reviews.Count(v => v.RecipeId == r.Id && v.DeletedAt == null))
                .SetProperty(r => r.RatingAverage, r => db.Reviews.Where(v => v.RecipeId == r.Id && v.DeletedAt == null).Average(v => (decimal?)v.Rating) ?? 0m),
                cancellationToken);
    }
}
