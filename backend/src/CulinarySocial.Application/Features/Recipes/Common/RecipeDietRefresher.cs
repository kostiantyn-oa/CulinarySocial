using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Domain.Dictionaries;
using CulinarySocial.Domain.Recipes;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Recipes.Common;

/// <summary>
/// Мітки дієт і алергени рецепта денормалізовані, тож після зміни інгредієнта в довіднику їх треба перерахувати:
/// інакше рецепт лишився б «веганським», хоча модератор уже зазначив, що продукт містить молоко.
/// </summary>
internal sealed class RecipeDietRefresher(IApplicationDbContext db)
{
    /// <summary>Рецепти з інгредієнтом — разом зі складом. Зміни збереже SaveChanges обробника.</summary>
    public Task<List<Recipe>> LoadRecipesAsync(Guid ingredientId, CancellationToken cancellationToken)
        => db.Recipes
            .Include(r => r.IngredientGroups).ThenInclude(g => g.Ingredients)
            .Where(r => r.IngredientGroups.Any(g => g.Ingredients.Any(i => i.IngredientId == ingredientId)))
            .ToListAsync(cancellationToken);

    /// <param name="changed">Уже змінений інгредієнт (ще не збережений, тому не читаємо його з БД повторно)</param>
    public async Task RefreshAsync(IReadOnlyCollection<Recipe> recipes, Ingredient changed, CancellationToken cancellationToken)
    {
        if (recipes.Count == 0)
        {
            return;
        }

        var otherIds = recipes.SelectMany(r => r.AllIngredients).Select(i => i.IngredientId).Where(id => id != changed.Id).Distinct().ToList();
        var facts = (await db.Ingredients.AsNoTracking().Include(i => i.Allergens).Where(i => otherIds.Contains(i.Id)).ToListAsync(cancellationToken))
            .Append(changed)
            .ToDictionary(i => i.Id, IngredientFacts.From);

        foreach (var recipe in recipes)
        {
            recipe.ApplyDietLabels(DietLabels.Calculate(recipe.AllIngredients.Select(i => i.IngredientId).Distinct().Select(id => facts[id]).ToList()));
        }
    }
}
