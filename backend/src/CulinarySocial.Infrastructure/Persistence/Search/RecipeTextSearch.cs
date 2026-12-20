using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Common.Text;
using CulinarySocial.Domain.Dictionaries;
using CulinarySocial.Domain.Recipes;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Infrastructure.Persistence.Search;

/// <summary>
/// Рецепт підходить, якщо запит є підрядком назви чи опису (ILIKE), або назва «схожа» на запит
/// (оператор pg_trgm «&lt;%»: word_similarity ≥ 0.6 — «млинци» знаходить «Млинці»),
/// або рецепт містить інгредієнт, у назві чи синонімах якого є запит.
/// ILIKE і «&lt;%» прискорюються GIN-індексами gin_trgm_ops на Title і Description.
/// </summary>
internal sealed class RecipeTextSearch : IRecipeTextSearch
{
    private const string Escape = LikePattern.EscapeCharacter;

    public IQueryable<Recipe> Filter(IQueryable<Recipe> recipes, IQueryable<Ingredient> ingredients, string text)
    {
        var contains = LikePattern.Contains(text);

        var matchingIngredientIds = ingredients
            .Where(i => EF.Functions.ILike(i.Name, contains, Escape)
                || i.Synonyms.Any(s => EF.Functions.ILike(s, contains, Escape)))
            .Select(i => i.Id);

        return recipes.Where(r =>
            EF.Functions.ILike(r.Title, contains, Escape)
            || (r.Description != null && EF.Functions.ILike(r.Description, contains, Escape))
            || EF.Functions.TrigramsAreWordSimilar(text, r.Title)
            || r.IngredientGroups.Any(g => g.Ingredients.Any(i => matchingIngredientIds.Contains(i.IngredientId))));
    }

    public IOrderedQueryable<Recipe> OrderByRelevance(IQueryable<Recipe> recipes, string text)
    {
        var startsWith = LikePattern.StartsWith(text);

        return recipes
            .OrderByDescending(r => EF.Functions.ILike(r.Title, startsWith, Escape))
            .ThenByDescending(r => EF.Functions.TrigramsWordSimilarity(text, r.Title));
    }
}
